using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal sealed class FootStepPlanner
    {
        private const float FULL_PHASE = 1f;

        private const float EVEN_SHARE = 0.5f;

        private const bool IS_GROUNDED_TARGET = true;

        private const float STEPS_PER_PERIOD = 2f;

        private readonly FootPlacementMemory _memory;
        private readonly FootPlacementConstraints _constraints;

        public FootStepPlanner(FootPlacementMemory memory, FootPlacementConstraints constraints)
        {
            _memory = memory;
            _constraints = constraints;
        }

        public void RefreshStepTargets(in FootPlacementFrame frame, float deltaTime)
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                int pair = FootLegIndices.PairOf(leg);

                UpdateStepTargetConstraints(leg, frame, deltaTime);

                bool isSwinging = _memory.StateOf(leg).Mode == FootMode.Stepping && _memory.StateOf(leg).IsLanding == false;

                if (isSwinging)
                    _constraints.KeepPawOrder(leg, frame.Rotation, frame.Pairs);
            }
        }

        private void UpdateStepTargetConstraints(int leg, in FootPlacementFrame frame, float deltaTime)
        {
            ref FootState foot = ref _memory.StateOf(leg);

            // Keep ledge targets fixed; future-hip clamping would pull them back to the edge.
            if (foot.Mode != FootMode.Stepping || foot.IsLanding || foot.IsOverLedge)
                return;

            int pair = FootLegIndices.PairOf(leg);
            CharacterProportions body = frame.Pairs[pair].Body;
            float swingShare = frame.SwingShare;
            CharacterAnimationSettings settings = frame.Settings;
            float remainingSwing = math.max(foot.SwingSeconds * (FULL_PHASE - foot.SwingProgress) - deltaTime, 0f);
            bool isCarriedByTurn = IsCarriedByTurn(frame.Pairs[pair]);
            quaternion turn = TurnOver(remainingSwing, frame);
            quaternion rotation = isCarriedByTurn ? math.mul(turn, frame.Rotation) : frame.Rotation;
            float3 velocity = isCarriedByTurn ? ChordVelocityOver(remainingSwing, frame) : _memory.Pairs[pair].Velocity;
            float3 pairRoot = isCarriedByTurn ? TurnedAroundRoot(_memory.Pairs[pair].Root, turn) : _memory.Pairs[pair].Root;
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float3 futureRoot = pairRoot + horizontal * remainingSwing;
            float3 futureHip = futureRoot + new float3(0f, body.HipHeight, 0f);
            StepLayout layout = StepLayout.Of(velocity, rotation, body, swingShare, settings);

            if (isCarriedByTurn)
                layout = layout.WithoutDiagonalSplit();

            if (layout.KeepsBesidePartner)
            {
                float3 partnerPlace = isCarriedByTurn
                    ? TurnedAroundRoot(_memory.HomeOf(FootLegIndices.PartnerOf(leg)), turn)
                    : _memory.StateOf(FootLegIndices.PartnerOf(leg)).Position;

                foot.SwingTo = FootStepper.ClampedBesideOther(
                    foot.SwingTo,
                    partnerPlace,
                    futureRoot,
                    rotation,
                    FootLegIndices.SideSignOf(leg),
                    body
                );
            }

            foot.SwingTo = FootStepper.ConstrainedToJoint(
                foot.SwingTo,
                futureHip,
                rotation,
                body.LegReach,
                body.FootClearance,
                body.StanceHalfWidth
            );
        }

        public bool TryStartStep(int leg, float driftShare, bool isForced, in FootPlacementFrame frame)
        {
            ref FootState foot = ref _memory.StateOf(leg);

            if (foot.Mode == FootMode.Stepping)
                return false;

            int pair = FootLegIndices.PairOf(leg);
            FootState partner = _memory.StateOf(FootLegIndices.PartnerOf(leg));
            bool isInStepWithPartner = IsInStepWithPartner(leg);
            float3 home = _memory.HomeOf(leg);
            float3 root = _memory.Pairs[pair].Root;
            float3 velocity = _memory.Pairs[pair].Velocity;
            CharacterProportions body = frame.Pairs[pair].Body;
            CharacterAnimationSettings settings = frame.Settings;
            bool isOutOfReach = FootMotion.IsOutOfReach(foot, _memory.Pairs[pair].Hip, frame.Rotation, body) || _constraints.IsPastSidewaysRoom(leg, frame.Pairs);
            float shortestStepInterval = STEPS_PER_PERIOD / math.max(settings.Legs.MaxStepsPerSecond, math.EPSILON);
            bool isTooSoon = isForced == false && isOutOfReach == false && foot.SecondsSinceStep < shortestStepInterval;

            if (isTooSoon)
                return false;

            float drift = math.distance(foot.Position, home);
            float yawDrift = math.abs(FootStepper.WrappedAngle(frame.BodyYaw - foot.Yaw));
            float reach = FootStepper.StepReachOf(home, velocity, root, frame.Rotation, body);
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            float halfStep = FootStepper.HalfStepLengthOf(speed, reach, body, frame.SwingShare, settings);
            bool hasDrifted = drift > halfStep * driftShare;
            bool hasTurned = yawDrift > math.radians(settings.Legs.MaxFootYawDrift);

            if (isForced == false && hasDrifted == false && hasTurned == false)
                return false;

            bool isOutrunningTheLegs = halfStep >= FootStepper.UsableStepReachOf(reach, settings) - math.EPSILON;
            bool isFarBehind = isOutrunningTheLegs && drift > halfStep * settings.Legs.FlightThresholdShare;
            bool waitsForPartner = isForced == false
                && partner.Mode == FootMode.Stepping
                && isInStepWithPartner == false
                && isFarBehind == false
                && isOutOfReach == false;

            if (waitsForPartner)
                return false;

            float3 target = IsCarriedByTurn(frame.Pairs[pair])
                ? TurningStepTargetOf(leg, home, body, frame)
                : FootStepper.StepTargetOf(
                    frame.World,
                    home,
                    velocity,
                    root,
                    frame.Rotation,
                    partner.Position,
                    FootLegIndices.SideSignOf(leg),
                    IS_GROUNDED_TARGET,
                    body,
                    frame.SwingSeconds,
                    halfStep,
                    StepLayout.Of(velocity, frame.Rotation, body, frame.SwingShare, settings),
                    settings
                );
            float targetYaw = FootMotion.PlantYawOf(frame.BodyYaw, frame.TurnRate, settings);

            bool isOntoLedge = target.y - foot.Rendered.y > settings.Legs.MaxFootRise;

            if (isOntoLedge)
                FootMotion.StartLedgeStep(ref foot, target, targetYaw, frame.SwingSeconds, settings);
            else
                FootMotion.StartStep(ref foot, target, targetYaw, frame.SwingSeconds, settings);

            return true;
        }

        public static bool IsCarriedByTurn(in LegPairLayout layout)
        {
            return layout.ForwardOffset != 0f;
        }

        private float3 TurningStepTargetOf(int leg, float3 home, in CharacterProportions body, in FootPlacementFrame frame)
        {
            float midStanceSeconds = frame.SwingSeconds + (frame.GaitPeriod - frame.SwingSeconds) * EVEN_SHARE;
            quaternion turn = TurnOver(midStanceSeconds, frame);
            float3 turnedHome = TurnedAroundRoot(home, turn);
            float3 turnedPartnerHome = TurnedAroundRoot(_memory.HomeOf(FootLegIndices.PartnerOf(leg)), turn);
            float3 turnedPairRoot = TurnedAroundRoot(_memory.Pairs[FootLegIndices.PairOf(leg)].Root, turn);
            quaternion turnedRotation = math.mul(turn, frame.Rotation);
            float3 chordVelocity = ChordVelocityOver(midStanceSeconds, frame);
            float reach = FootStepper.StepReachOf(turnedHome, chordVelocity, turnedPairRoot, turnedRotation, body);
            float halfStep = BodyHalfStepOf(reach, body, frame);
            StepLayout layout = StepLayout.Of(chordVelocity, turnedRotation, body, frame.SwingShare, frame.Settings).WithoutDiagonalSplit();

            return FootStepper.StepTargetOf(
                frame.World,
                turnedHome,
                chordVelocity,
                turnedPairRoot,
                turnedRotation,
                turnedPartnerHome,
                FootLegIndices.SideSignOf(leg),
                IS_GROUNDED_TARGET,
                body,
                frame.SwingSeconds,
                halfStep,
                layout,
                frame.Settings
            );
        }

        private float BodyHalfStepOf(float reach, in CharacterProportions body, in FootPlacementFrame frame)
        {
            float speed = math.length(new float3(_memory.BodyVelocity.x, 0f, _memory.BodyVelocity.z));
            float usable = FootStepper.UsableStepReachOf(reach, frame.Settings);
            float stanceSeconds = math.max(frame.GaitPeriod - frame.SwingSeconds, 0f);
            float shortest = math.min(frame.Settings.Legs.MinHalfStepLength, usable);

            return math.clamp(stanceSeconds * speed * EVEN_SHARE, shortest, usable);
        }

        private float3 ChordVelocityOver(float seconds, in FootPlacementFrame frame)
        {
            quaternion halfTurn = TurnOver(seconds * EVEN_SHARE, frame);

            return math.mul(halfTurn, _memory.BodyVelocity);
        }

        private static quaternion TurnOver(float seconds, in FootPlacementFrame frame)
        {
            return quaternion.RotateY(frame.SteadyTurnRate * seconds);
        }

        private float3 TurnedAroundRoot(float3 point, quaternion turn)
        {
            return _memory.PreviousRoot + math.mul(turn, point - _memory.PreviousRoot);
        }

        private bool IsInStepWithPartner(int leg)
        {
            return _memory.PhaseOf(leg) == _memory.PhaseOf(FootLegIndices.PartnerOf(leg));
        }
    }
}
