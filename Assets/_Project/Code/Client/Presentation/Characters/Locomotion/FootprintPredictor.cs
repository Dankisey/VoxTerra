using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal sealed class FootprintPredictor
    {
        private const bool IS_GROUNDED_TARGET = true;
        private const float HALF = 0.5f;
        private const float STEP_PROBE_DOWN = 0.5f;

        // Keeps sideways feet a little further apart than the closest they may come, so separation never pushes planted feet.
        public const float SIDEWAYS_STANCE_MARGIN = 0.03f;

        private readonly FootPlacementMemory _memory;
        private readonly BodyPathPredictor _path;
        private readonly FootGroundQuery _footGroundQuery;
        private readonly FootLegIndices _footLegIndices;

        public FootprintPredictor(FootPlacementMemory memory, BodyPathPredictor path,
            FootGroundQuery footGroundQueryDependency,
            FootLegIndices footLegIndicesDependency
        )
        {
            _footGroundQuery = footGroundQueryDependency;
            _footLegIndices = footLegIndicesDependency;
            _memory = memory;
            _path = path;
        }

        // Where the leg's standing point under its girdle will be after the given time, on the predicted path.
        public Footprint HomeAfter(int leg, float seconds, in FootPlacementFrame frame)
        {
            LegAnimationSettings legs = frame.Settings.Legs;
            int pair = _footLegIndices.PairOf(leg);
            CharacterProportions body = frame.Pairs[pair].Body;
            float bodyTurn = BodyTurnAfter(seconds, frame);
            quaternion rotation = math.mul(quaternion.RotateY(bodyTurn), frame.Rotation);
            float halfWidth = StanceHalfWidthOf(rotation, body);
            float3 offset = new float3(_footLegIndices.SideSignOf(leg) * halfWidth, 0f, frame.Pairs[pair].ForwardOffset);
            float3 position = RootAfter(seconds, legs, frame) + math.mul(rotation, offset);
            position.y = _memory.HomeOf(leg).y;

            return new Footprint(position, frame.BodyYaw + bodyTurn);
        }

        public Footprint FootprintAfter(int leg, float seconds, in FootPlacementFrame frame)
        {
            Footprint home = HomeAfter(leg, seconds, frame);
            int pair = _footLegIndices.PairOf(leg);
            CharacterProportions body = frame.Pairs[pair].Body;
            float3 position = home.Position;
            float ground = _footGroundQuery.SupportedGroundOf(frame.World, _memory.Pairs[pair].Root, position, IS_GROUNDED_TARGET, frame.Settings);

            // Creature girdles hop onto blocks with both paws instead.
            bool climbsStepsInTheCycle = _memory.Gaits == null;

            if (climbsStepsInTheCycle && TryFindStepTop(position, RootAfter(seconds, frame.Settings.Legs, frame), body, frame, out float stepTop))
                ground = stepTop;

            position.y = ground + body.AnkleHeight;
            position = _footGroundQuery.PushedOutOfSolids(frame.World, position, _memory.HomeOf(leg));

            return new Footprint(position, home.Yaw);
        }

        // Walking sideways, the feet stand wider apart by the sideways step, so one never crosses in front of the other.
        private float StanceHalfWidthOf(quaternion rotation, in CharacterProportions body)
        {
            float3 bodyRight = math.mul(rotation, math.right());
            float sidewaysSpeed = math.abs(math.dot(_path.Velocity, bodyRight));
            float sidewaysStep = sidewaysSpeed * _memory.CyclePeriod * HALF;
            float halfWidth = (body.MinFootSeparation + sidewaysStep) * HALF + SIDEWAYS_STANCE_MARGIN * body.Scale;

            return math.clamp(halfWidth, body.StanceHalfWidth, math.max(body.MaxFootSideways, body.StanceHalfWidth));
        }

        // A foot steps up onto a block the body will be standing on, once the shown body has risen enough to reach it:
        // a block can be higher than the hips, and feet never rise above them.
        private bool TryFindStepTop(float3 foot, float3 rootThen, in CharacterProportions body, in FootPlacementFrame frame, out float stepTop)
        {
            LegAnimationSettings legs = frame.Settings.Legs;
            float lowestStep = frame.Root.y + legs.MaxFootRise;
            float3 bodyProbe = new float3(rootThen.x, frame.Root.y, rootThen.z);
            float3 footProbe = new float3(foot.x, frame.Root.y, foot.z);
            stepTop = frame.Root.y;

            bool hasBodyStep = _footGroundQuery.TryFindStandableGround(frame.World, bodyProbe, legs.StepClimbHeight, STEP_PROBE_DOWN, out float bodyGround)
                && bodyGround > lowestStep;

            if (hasBodyStep == false)
                return false;

            bool hasFootStep = _footGroundQuery.TryFindStandableGround(frame.World, footProbe, legs.StepClimbHeight, STEP_PROBE_DOWN, out stepTop)
                && stepTop > lowestStep;
            float highestFoot = frame.Root.y + body.HipHeight - body.FootClearance;
            bool canReachTheStep = stepTop + body.AnkleHeight <= highestFoot || _memory.IsBodyClimbingAStep;

            return hasFootStep && canReachTheStep;
        }

        private float BodyTurnAfter(float seconds, in FootPlacementFrame frame)
        {
            bool turnsToTravel = _memory.HasOwnHeading == false;

            return _path.BodyTurnOver(seconds, frame.BodyYaw, turnsToTravel, frame.Settings.Legs);
        }

        private float3 RootAfter(float seconds, LegAnimationSettings legs, in FootPlacementFrame frame)
        {
            return frame.Root + _path.ShiftOver(seconds, legs);
        }
    }
}
