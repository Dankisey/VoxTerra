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

        private const float NO_TURN_LEAD = 0f;

        private readonly FootPlacementMemory _memory;
        private readonly FootPlacementConstraints _constraints;
        private readonly FootCadence _footCadence;
        private readonly FootLegIndices _footLegIndices;
        private readonly FootMotion _footMotion;
        private readonly FootMotionMath _footMotionMath;
        private readonly FootReach _footReach;
        private readonly FootStepper _footStepper;
        private readonly FootTurnRules _footTurnRules;
        private readonly StepLayoutCalculator _stepLayoutCalculator;

        public FootStepPlanner(FootPlacementMemory memory, FootPlacementConstraints constraints,
            FootCadence footCadenceDependency,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            FootMotionMath footMotionMathDependency,
            FootReach footReachDependency,
            FootStepper footStepperDependency,
            FootTurnRules footTurnRulesDependency,
            StepLayoutCalculator stepLayoutCalculatorDependency
        )
        {
            _footCadence = footCadenceDependency;
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
            _footMotionMath = footMotionMathDependency;
            _footReach = footReachDependency;
            _footStepper = footStepperDependency;
            _footTurnRules = footTurnRulesDependency;
            _stepLayoutCalculator = stepLayoutCalculatorDependency;
            _memory = memory;
            _constraints = constraints;
        }

        public void RefreshStepTargets(in FootPlacementFrame frame, float deltaTime)
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                int pair = _footLegIndices.PairOf(leg);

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

            RetargetIfTurnedAway(leg, frame);

            int pair = _footLegIndices.PairOf(leg);
            CharacterProportions body = frame.Pairs[pair].Body;
            StrideShape stride = frame.Stride;
            CharacterAnimationSettings settings = frame.Settings;
            float remainingSwing = math.max(foot.SwingSeconds * (FULL_PHASE - foot.SwingProgress) - deltaTime, 0f);
            bool isCarriedByTurn = _footTurnRules.IsCarriedByTurn(frame.Pairs[pair], frame.SteadyTurnRate, _memory.HeadingCatchUpTurn, _memory.BodyVelocity);
            quaternion turn = TurnOver(remainingSwing, frame);
            quaternion rotation = isCarriedByTurn ? math.mul(turn, frame.Rotation) : frame.Rotation;
            float3 velocity = isCarriedByTurn ? ChordVelocityOver(remainingSwing, frame) : _memory.Pairs[pair].Velocity;
            float3 pairRoot = isCarriedByTurn ? TurnedAroundRoot(_memory.Pairs[pair].Root, turn) : _memory.Pairs[pair].Root;
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float3 futureRoot = pairRoot + horizontal * remainingSwing;
            float3 futureHip = futureRoot + new float3(0f, body.HipHeight, 0f);
            StepLayout layout = _stepLayoutCalculator.Of(velocity, rotation, body, stride, settings);

            if (isCarriedByTurn)
                layout = layout.WithoutDiagonalSplit();

            if (layout.KeepsBesidePartner)
            {
                float3 partnerPlace = isCarriedByTurn
                    ? PartnerHomeAtLanding(leg, turn, futureRoot - pairRoot, frame)
                    : PartnerPlaceOf(leg, frame);

                foot.SwingTo = _footReach.ClampedBesideOther(
                    foot.SwingTo,
                    partnerPlace,
                    futureRoot,
                    rotation, _footLegIndices.SideSignOf(leg),
                    body
                );
            }

            foot.SwingTo = _footReach.ConstrainedToJoint(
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

            int pair = _footLegIndices.PairOf(leg);
            FootState partner = _memory.StateOf(_footLegIndices.PartnerOf(leg));
            bool isInStepWithPartner = IsInStepWithPartner(leg);
            float3 home = _memory.HomeOf(leg);
            float3 root = _memory.Pairs[pair].Root;
            float3 velocity = _memory.Pairs[pair].Velocity;
            CharacterProportions body = frame.Pairs[pair].Body;
            CharacterAnimationSettings settings = frame.Settings;
            float yawDrift = math.abs(_footMotionMath.WrappedAngle(frame.BodyYaw - foot.Yaw));
            bool isTurnStep = yawDrift > math.radians(settings.Legs.TurnStepYawDegrees);
            bool isOutOfReach = _footMotion.IsOutOfReach(foot, _memory.Pairs[pair].Hip, frame.Rotation, body) || _constraints.IsPastSidewaysRoom(leg, frame.Pairs);
            float shortestStepInterval = STEPS_PER_PERIOD / math.max(settings.Legs.MaxStepsPerSecond, math.EPSILON);
            bool isTooSoon = isForced == false && isOutOfReach == false && isTurnStep == false && foot.SecondsSinceStep < shortestStepInterval;

            if (isTooSoon)
                return false;

            float drift = math.distance(foot.Position, home);
            float reach = _footReach.StepReachOf(home, velocity, root, frame.Rotation, body);
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            float halfStep = HalfStepOf(leg, frame);
            float yawDriftLimit = _footCadence.FootYawDriftLimitOf(speed, settings);
            bool hasDrifted = drift > halfStep * driftShare;
            bool hasTurned = yawDrift > math.radians(yawDriftLimit);

            if (isForced == false && hasDrifted == false && hasTurned == false)
                return false;

            bool isOutrunningTheLegs = halfStep >= _footReach.UsableStepReachOf(reach, settings) - math.EPSILON;
            bool isFarBehind = isOutrunningTheLegs && drift > halfStep * settings.Legs.FlightThresholdShare;
            bool waitsForPartner = isForced == false
                && partner.Mode == FootMode.Stepping
                && isInStepWithPartner == false
                && isFarBehind == false
                && isOutOfReach == false;

            if (waitsForPartner)
                return false;

            float3 target = StepTargetOf(leg, halfStep, frame);
            float targetYaw = PlantYawOf(frame);

            bool isOntoLedge = target.y - foot.Rendered.y > settings.Legs.MaxFootRise;

            if (isOntoLedge)
                _footMotion.StartLedgeStep(ref foot, target, targetYaw, frame.SwingSeconds, settings);
            else
                _footMotion.StartStep(ref foot, target, targetYaw, frame.SwingSeconds, frame.SwingArcHeight);

            return true;
        }

        // A sharp turn leaves a swinging foot aimed along the old heading, so it picks a new landing point from where it is.
        private void RetargetIfTurnedAway(int leg, in FootPlacementFrame frame)
        {
            ref FootState foot = ref _memory.StateOf(leg);
            CharacterAnimationSettings settings = frame.Settings;
            float targetYaw = PlantYawOf(frame);
            float landingYawOffset = math.abs(_footMotionMath.WrappedAngle(targetYaw - foot.SwingToYaw));
            bool hasTurnedAway = landingYawOffset > math.radians(settings.Legs.SwingRetargetYawDegrees);

            if (hasTurnedAway == false)
                return;

            float3 target = StepTargetOf(leg, HalfStepOf(leg, frame), frame);
            float remainingSwing = foot.SwingSeconds * (FULL_PHASE - math.saturate(foot.SwingProgress));
            float swingSeconds = math.max(remainingSwing, frame.SwingSeconds * EVEN_SHARE);

            _footMotion.StartStep(ref foot, target, targetYaw, swingSeconds, frame.SwingArcHeight);
        }

        private float HalfStepOf(int leg, in FootPlacementFrame frame)
        {
            int pair = _footLegIndices.PairOf(leg);
            float3 velocity = _memory.Pairs[pair].Velocity;
            CharacterProportions body = frame.Pairs[pair].Body;
            float reach = _footReach.StepReachOf(_memory.HomeOf(leg), velocity, _memory.Pairs[pair].Root, frame.Rotation, body);
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));

            return _footCadence.HalfStepLengthOf(speed, reach, body, frame.Stride, frame.Settings);
        }

        private float3 StepTargetOf(int leg, float halfStep, in FootPlacementFrame frame)
        {
            int pair = _footLegIndices.PairOf(leg);
            float3 home = _memory.HomeOf(leg);
            float3 velocity = _memory.Pairs[pair].Velocity;
            CharacterProportions body = frame.Pairs[pair].Body;

            if (_footTurnRules.IsCarriedByTurn(frame.Pairs[pair], frame.SteadyTurnRate, _memory.HeadingCatchUpTurn, _memory.BodyVelocity))
                return TurningStepTargetOf(leg, home, halfStep, body, frame);

            return _footStepper.StepTargetOf(
                frame.World,
                home,
                velocity,
                _memory.Pairs[pair].Root,
                frame.Rotation,
                PartnerPlaceOf(leg, frame),
                _footLegIndices.SideSignOf(leg),
                IS_GROUNDED_TARGET,
                body,
                frame.SwingSeconds,
                halfStep,
                _stepLayoutCalculator.Of(velocity, frame.Rotation, body, frame.Stride, frame.Settings),
                frame.Settings
            );
        }

        private float3 TurningStepTargetOf(int leg, float3 home, float straightHalfStep, in CharacterProportions body, in FootPlacementFrame frame)
        {
            bool isOffsetGirdle = frame.Pairs[_footLegIndices.PairOf(leg)].ForwardOffset != 0f;
            float predictionSeconds = isOffsetGirdle ? MidStanceSecondsOf(frame) : StraightLeadSecondsOf(straightHalfStep, frame);
            quaternion turn = TurnOver(predictionSeconds, frame);
            float3 turnedHome = TurnedAroundRoot(home, turn);
            float3 turnedPartnerHome = TurnedAroundRoot(_memory.HomeOf(_footLegIndices.PartnerOf(leg)), turn);
            float3 turnedPairRoot = TurnedAroundRoot(_memory.Pairs[_footLegIndices.PairOf(leg)].Root, turn);
            quaternion turnedRotation = math.mul(turn, frame.Rotation);
            float3 chordVelocity = ChordVelocityOver(predictionSeconds, frame);
            float reach = _footReach.StepReachOf(turnedHome, chordVelocity, turnedPairRoot, turnedRotation, body);
            float halfStep = isOffsetGirdle ? BodyHalfStepOf(reach, body, frame) : straightHalfStep;
            StepLayout layout = _stepLayoutCalculator.Of(chordVelocity, turnedRotation, body, frame.Stride, frame.Settings).WithoutDiagonalSplit();
            float3 chordShift = new float3(chordVelocity.x, 0f, chordVelocity.z) * predictionSeconds;
            float3 partnerBoundary = isOffsetGirdle ? turnedPartnerHome : turnedPartnerHome + chordShift;

            return _footStepper.StepTargetOf(
                frame.World,
                turnedHome,
                chordVelocity,
                turnedPairRoot,
                turnedRotation,
                partnerBoundary,
                _footLegIndices.SideSignOf(leg),
                IS_GROUNDED_TARGET,
                body,
                frame.SwingSeconds,
                halfStep,
                layout,
                frame.Settings
            );
        }

        // A centered pair moves along the arc with its partner, so the partner's home travels the same chord.
        private float3 PartnerHomeAtLanding(int leg, quaternion turn, float3 chordShift, in FootPlacementFrame frame)
        {
            float3 turnedPartnerHome = TurnedAroundRoot(_memory.HomeOf(_footLegIndices.PartnerOf(leg)), turn);
            bool isOffsetGirdle = frame.Pairs[_footLegIndices.PairOf(leg)].ForwardOffset != 0f;

            return isOffsetGirdle ? turnedPartnerHome : turnedPartnerHome + chordShift;
        }

        private float MidStanceSecondsOf(in FootPlacementFrame frame)
        {
            return frame.SwingSeconds + (frame.GaitPeriod - frame.SwingSeconds) * EVEN_SHARE;
        }

        // The same lead time as a straight step, so a centered pair plants where its home will be on the arc.
        private float StraightLeadSecondsOf(float halfStep, in FootPlacementFrame frame)
        {
            float speed = math.length(new float3(_memory.BodyVelocity.x, 0f, _memory.BodyVelocity.z));
            float swingLeadSeconds = frame.SwingSeconds * frame.Settings.Legs.StepLeadShare;

            if (speed <= math.EPSILON)
                return swingLeadSeconds;

            return swingLeadSeconds + halfStep / speed;
        }

        private float BodyHalfStepOf(float reach, in CharacterProportions body, in FootPlacementFrame frame)
        {
            float speed = math.length(new float3(_memory.BodyVelocity.x, 0f, _memory.BodyVelocity.z));
            float usable = _footReach.UsableStepReachOf(reach, frame.Settings);
            float stanceSeconds = math.max(frame.GaitPeriod - frame.SwingSeconds, 0f);
            float shortest = math.min(frame.Settings.Legs.MinHalfStepLength, usable);

            return math.clamp(stanceSeconds * speed * EVEN_SHARE, shortest, usable);
        }

        // A body catching up with its travel heading turns alone and soon faces it; the travel direction stays where it is.
        private float3 ChordVelocityOver(float seconds, in FootPlacementFrame frame)
        {
            if (IsCatchingUpWithHeading())
                return _memory.BodyVelocity;

            quaternion halfTurn = TurnOver(seconds * EVEN_SHARE, frame);

            return math.mul(halfTurn, _memory.BodyVelocity);
        }

        private quaternion TurnOver(float seconds, in FootPlacementFrame frame)
        {
            float turn = IsCatchingUpWithHeading() ? _memory.HeadingCatchUpTurn : frame.SteadyTurnRate * seconds;

            return quaternion.RotateY(turn);
        }

        private float PlantYawOf(in FootPlacementFrame frame)
        {
            if (IsCatchingUpWithHeading())
                return _footMotion.PlantYawOf(frame.BodyYaw + _memory.HeadingCatchUpTurn, NO_TURN_LEAD, frame.Settings);

            float turnLead = frame.TurnRate * frame.Settings.Legs.FootTurnLeadSeconds;

            return _footMotion.PlantYawOf(frame.BodyYaw, turnLead, frame.Settings);
        }

        // A planted partner still facing the old heading steps next; spacing from where it stands now would chain the feet outward.
        private float3 PartnerPlaceOf(int leg, in FootPlacementFrame frame)
        {
            int partnerLeg = _footLegIndices.PartnerOf(leg);
            FootState partner = _memory.StateOf(partnerLeg);
            float partnerYawOffset = math.abs(_footMotionMath.WrappedAngle(PlantYawOf(frame) - partner.Yaw));
            bool isPartnerTurnedAway = partner.Mode == FootMode.Planted && partnerYawOffset > math.radians(frame.Settings.Legs.SwingRetargetYawDegrees);

            return isPartnerTurnedAway ? _memory.HomeOf(partnerLeg) : partner.Position;
        }

        private bool IsCatchingUpWithHeading()
        {
            return _memory.HeadingCatchUpTurn != 0f;
        }

        private float3 TurnedAroundRoot(float3 point, quaternion turn)
        {
            return _memory.PreviousRoot + math.mul(turn, point - _memory.PreviousRoot);
        }

        private bool IsInStepWithPartner(int leg)
        {
            return _memory.PhaseOf(leg) == _memory.PhaseOf(_footLegIndices.PartnerOf(leg));
        }
    }
}
