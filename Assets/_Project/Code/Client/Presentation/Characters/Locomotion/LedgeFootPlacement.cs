using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal sealed class LedgeFootPlacement
    {
        private const int NO_LEG = -1;

        private const float LEDGE_SEARCH_STEP = 0.1f;

        private const float LEDGE_PROBE_SPANS = 2f;

        private readonly FootPlacementMemory _memory;
        private readonly GaitStepScheduler _scheduler;
        private readonly FootGroundQuery _footGroundQuery;
        private readonly FootLegIndices _footLegIndices;
        private readonly FootMotion _footMotion;
        private readonly FootReachLimit _footReachLimit;

        public LedgeFootPlacement(FootPlacementMemory memory, GaitStepScheduler scheduler,
            FootGroundQuery footGroundQueryDependency,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            FootReachLimit footReachLimitDependency
        )
        {
            _footGroundQuery = footGroundQueryDependency;
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
            _footReachLimit = footReachLimitDependency;
            _memory = memory;
            _scheduler = scheduler;
        }

        public bool TryBegin(in FootPlacementFrame frame, float3 root)
        {
            return _memory.LeadingLedgeLeg != NO_LEG || TryStartLedgeStep(frame, root);
        }

        private bool TryStartLedgeStep(in FootPlacementFrame frame, float3 root)
        {
            int leg = LedgeLegOf();

            if (TryFindLedgeTarget(leg, root, root.y, frame, out float3 target) == false)
                return false;

            _footMotion.StartLedgeStep(ref _memory.StateOf(leg), target, frame.BodyYaw, frame.Settings.Legs.StepUpSwingSeconds, frame.Settings);
            _memory.LeadingLedgeLeg = leg;
            _memory.HasTrailingLegStartedOnLedge = false;
            ReplantWhereDrawn();

            return true;
        }

        private void ReplantWhereDrawn()
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                FootState foot = _memory.StateOf(leg);

                if (foot.Mode != FootMode.Planted)
                    continue;

                float3 drawnOnGround = new float3(foot.Rendered.x, foot.Position.y, foot.Rendered.z);
                _footMotion.Plant(ref _memory.StateOf(leg), drawnOnGround, foot.Yaw);
            }
        }

        public void StartTrailingLedgeStepWhenDue(in FootPlacementFrame frame, float3 root)
        {
            int trailing = _footLegIndices.PartnerOf(_memory.LeadingLedgeLeg);
            bool isTrailingPlanted = _memory.StateOf(trailing).Mode == FootMode.Planted;

            if (_memory.HasTrailingLegStartedOnLedge || isTrailingPlanted == false)
                return;

            bool isLeadOnLedge = _memory.StateOf(_memory.LeadingLedgeLeg).Mode == FootMode.Planted;
            CharacterProportions body = frame.Pairs[_footLegIndices.PairOf(trailing)].Body;
            float stretchedReach = _footReachLimit.StretchedReachOf(body, frame.Settings);
            bool isOverstretched = math.distance(_memory.StateOf(trailing).Position, _memory.Pairs[_footLegIndices.PairOf(trailing)].Hip) > stretchedReach;

            if (isLeadOnLedge == false && isOverstretched == false)
                return;

            float trailingGround = _memory.StateOf(trailing).Position.y - body.AnkleHeight;

            if (TryFindLedgeTarget(trailing, root, trailingGround, frame, out float3 target) == false)
                return;

            _footMotion.StartLedgeStep(ref _memory.StateOf(trailing), target, frame.BodyYaw, frame.Settings.Legs.StepUpSwingSeconds, frame.Settings);
            _memory.HasTrailingLegStartedOnLedge = true;
        }

        private int LedgeLegOf()
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                if (_memory.StateOf(leg).Mode == FootMode.Stepping)
                    return leg;
            }

            return _memory.NextLeg;
        }

        private bool TryFindLedgeTarget(int leg, float3 root, float baseGround, in FootPlacementFrame frame, out float3 target)
        {
            target = root;
            LegAnimationSettings legs = frame.Settings.Legs;
            CharacterProportions body = frame.Pairs[_footLegIndices.PairOf(leg)].Body;
            float3 side = math.mul(frame.Rotation, new float3(_footLegIndices.SideSignOf(leg) * body.StanceHalfWidth, 0f, 0f));
            float searchDistance = legs.StepUpSearchDistance * body.Scale;
            int probes = (int)math.ceil(searchDistance / LEDGE_SEARCH_STEP);

            for (int probe = 0; probe <= probes; probe++)
            {
                float3 point = root + _memory.StepUpDirection * (probe * LEDGE_SEARCH_STEP) + side;

                if (TryFindGroundAbove(point, root.y, baseGround, legs, frame.World, out float _) == false)
                    continue;

                float3 onLedge = point + _memory.StepUpDirection * (legs.StepUpFootPastEdge * body.Scale);

                if (TryFindGroundAbove(onLedge, root.y, baseGround, legs, frame.World, out float ledgeTop) == false)
                    return false;

                target = new float3(onLedge.x, ledgeTop + body.AnkleHeight, onLedge.z);

                return true;
            }

            return false;
        }

        private bool TryFindGroundAbove(float3 point, float feetHeight, float baseGround, LegAnimationSettings legs, IWorld world, out float ground)
        {
            float3 probeFrom = new float3(point.x, feetHeight + legs.GroundProbeDown, point.z);
            bool hasGround = _footGroundQuery.TryFindGround(world, probeFrom, 0f, legs.GroundProbeDown * LEDGE_PROBE_SPANS, out ground);

            return hasGround && ground > baseGround + legs.MaxFootRise;
        }

        public void FinishSteppingUp()
        {
            if (_memory.LeadingLedgeLeg == NO_LEG)
                return;

            int next = _memory.HasTrailingLegStartedOnLedge ? _memory.LeadingLedgeLeg : _footLegIndices.PartnerOf(_memory.LeadingLedgeLeg);

            _scheduler.BeginStepSequence(next);
            _memory.LeadingLedgeLeg = NO_LEG;
            _memory.HasTrailingLegStartedOnLedge = false;
        }
    }
}
