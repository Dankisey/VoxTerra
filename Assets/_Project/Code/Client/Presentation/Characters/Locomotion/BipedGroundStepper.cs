using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    // Both legs follow one cycle half a turn apart. A leg lifts when the cycle reaches it and lands where its home
    // under the body will be in the middle of its next support, aimed again on every frame of the swing.
    // A leg with nowhere to go stays parked; the cycle stops once both are parked.
    internal sealed class BipedGroundStepper : IGroundStepper
    {
        private const int NO_LEG = -1;
        private const int LEFT = 0;
        private const int RIGHT = 1;
        private const float FULL_PHASE = 1f;
        private const float HALF = 0.5f;
        private const float MIN_PACING_TURN_RATE = 0.1f;
        private const float FIRST_HALF_OF_SWING = 0.5f;
        private const float BOTH_SIDES = 2f;
        private const float STANDING_TOLERANCE = 0.02f;

        private readonly FootPlacementMemory _memory;
        private readonly BodyPathPredictor _path;
        private readonly FootprintPredictor _footprints;
        private readonly FootPlacementConstraints _constraints;
        private readonly LeadingLegFinder _leadingLegFinder;
        private readonly FootCadence _footCadence;
        private readonly FootLegIndices _footLegIndices;
        private readonly FootMotion _footMotion;
        private readonly FootMotionMath _footMotionMath;

        public BipedGroundStepper(
            FootPlacementMemory memory,
            BodyPathPredictor path,
            FootprintPredictor footprints,
            FootPlacementConstraints constraints,
            LeadingLegFinder leadingLegFinder,
            FootCadence footCadenceDependency,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            FootMotionMath footMotionMathDependency
        )
        {
            _footCadence = footCadenceDependency;
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
            _footMotionMath = footMotionMathDependency;
            _memory = memory;
            _path = path;
            _footprints = footprints;
            _constraints = constraints;
            _leadingLegFinder = leadingLegFinder;
        }

        public void Advance(in FootPlacementFrame frame, bool hasJustStopped)
        {
            UpdateCyclePeriod(frame);

            float swingSeconds = _footCadence.SwingSecondsForPeriod(_memory.CyclePeriod, frame.Stride, frame.Settings);
            float stanceSeconds = math.max(_memory.CyclePeriod - swingSeconds, 0f);
            float liftLeadSeconds = swingSeconds + stanceSeconds * HALF;

            AimSwingingFeet(frame, swingSeconds, stanceSeconds);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.Advance(ref _memory.StateOf(leg), frame.DeltaTime);

            if (_memory.IsCycleRunning)
                AdvanceCycle(frame, swingSeconds, liftLeadSeconds);
            else
                StartCycleIfNeeded(frame, swingSeconds, liftLeadSeconds);

            LiftStretchedLegIfAny(frame, swingSeconds, liftLeadSeconds);
        }

        public void RestartFrom(int leg)
        {
            _memory.IsCycleRunning = false;
            _memory.PreferredLeader = leg;
            ClearLiftChecks();
        }

        public void Reset()
        {
            RestartFrom(NO_LEG);
            _memory.GaitPhase = 0f;
            _memory.CyclePeriod = 0f;
        }

        // A stopping body keeps its last pace, so the feet gather under it as quickly as they walked.
        private void UpdateCyclePeriod(in FootPlacementFrame frame)
        {
            float speed = _path.Speed;
            float turnRate = math.abs(_path.TurnRate);
            bool isMoving = speed > _footCadence.StoppingSpeedOf(frame.Settings);
            bool isTurning = turnRate > MIN_PACING_TURN_RATE;
            bool hasNoPace = _memory.CyclePeriod <= 0f;

            if (isMoving || isTurning || hasNoPace)
                _memory.CyclePeriod = SidewaysLimitedPeriodOf(_footCadence.GaitPeriodOf(speed, turnRate, frame.TimingBody, frame.Stride, frame.Settings), frame);
        }

        // Sideways the feet stay on their own sides and within reach while the body slides past them,
        // so a fast sideways walk takes shorter, quicker steps.
        private float SidewaysLimitedPeriodOf(float period, in FootPlacementFrame frame)
        {
            CharacterProportions body = frame.TimingBody;
            float3 bodyRight = math.mul(frame.Rotation, math.right());
            float sidewaysSpeed = math.abs(math.dot(_path.Velocity, bodyRight));

            if (sidewaysSpeed <= math.EPSILON)
                return period;

            float reach = math.sqrt(math.max(body.LegReach * body.LegReach - body.LegDrop * body.LegDrop, 0f));
            float widestStance = BOTH_SIDES * math.min(reach, math.max(body.MaxFootSideways, body.StanceHalfWidth));
            float margins = BOTH_SIDES * FootprintPredictor.SIDEWAYS_STANCE_MARGIN * body.Scale;
            float room = math.max(widestStance - body.MinFootSeparation - margins, 0f);
            float supportShare = FULL_PHASE - frame.Stride.SwingShare;
            float sidewaysPeriod = room / (sidewaysSpeed * (HALF + supportShare));
            float fastestPeriod = BOTH_SIDES / math.max(frame.Settings.Legs.MaxStepsPerSecond, math.EPSILON);

            return math.max(math.min(period, sidewaysPeriod), fastestPeriod);
        }

        private void AimSwingingFeet(in FootPlacementFrame frame, float swingSeconds, float stanceSeconds)
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                FootState foot = _memory.StateOf(leg);
                bool isWalkingSwing = foot.Mode == FootMode.Stepping && foot.IsLanding == false;

                if (isWalkingSwing)
                    AimSwing(leg, frame, swingSeconds, stanceSeconds);
            }
        }

        // A swing keeps the current pace, and its landing point is followed at once early in the swing
        // and ever more firmly towards contact; its height always follows the ground, so the foot never lands inside it.
        private void AimSwing(int leg, in FootPlacementFrame frame, float swingSeconds, float stanceSeconds)
        {
            ref FootState foot = ref _memory.StateOf(leg);
            float progress = math.saturate(foot.SwingProgress);
            foot.SwingSeconds = swingSeconds;
            float remainingSeconds = foot.SwingSeconds * (FULL_PHASE - progress);
            Footprint footprint = _footprints.FootprintAfter(leg, remainingSeconds + stanceSeconds * HALF, frame);
            bool climbsAStep = footprint.Position.y - foot.SwingFrom.y > frame.Settings.Legs.MaxFootRise;

            if (climbsAStep && foot.IsOverLedge == false && progress < FIRST_HALF_OF_SWING)
            {
                RestartAsStepClimb(leg, footprint, remainingSeconds, frame);

                return;
            }

            float settleTimeConstant = frame.Settings.Legs.LandingSettleTimeConstant * progress;

            float3 settledTarget = _footMotionMath.SmoothedTowards(foot.SwingTo, footprint.Position, frame.DeltaTime, settleTimeConstant);
            foot.SwingTo = new float3(settledTarget.x, footprint.Position.y, settledTarget.z);
            foot.SwingToYaw = _footMotionMath.SmoothedAngleTowards(foot.SwingToYaw, footprint.Yaw, frame.DeltaTime, settleTimeConstant);
            foot.SwingBend = SwingBendOf(leg, foot, progress, remainingSeconds, frame);
        }

        // A swing that finds a step ahead goes up over its edge first, from where the foot is now.
        private void RestartAsStepClimb(int leg, in Footprint footprint, float remainingSeconds, in FootPlacementFrame frame)
        {
            ref FootState foot = ref _memory.StateOf(leg);
            float shortestSwing = frame.Settings.Legs.MinSwingTicks * SimulationTime.TICK_DELTA;

            _footMotion.StartLedgeStep(ref foot, footprint.Position, footprint.Yaw, math.max(remainingSeconds, shortestSwing), frame.Settings);
            foot.SwingFromHome = _footprints.HomeAfter(leg, 0f, frame).Position;
        }

        // A foot follows the curve its home travels under a turning body instead of cutting straight across it.
        private float3 SwingBendOf(int leg, in FootState foot, float progress, float remainingSeconds, in FootPlacementFrame frame)
        {
            Footprint homeAtLanding = _footprints.HomeAfter(leg, remainingSeconds, frame);
            float3 straightHome = math.lerp(foot.SwingFromHome, homeAtLanding.Position, progress);
            float3 bend = _footprints.HomeAfter(leg, 0f, frame).Position - straightHome;

            return new float3(bend.x, 0f, bend.z);
        }

        private void AdvanceCycle(in FootPlacementFrame frame, float swingSeconds, float liftLeadSeconds)
        {
            float previousPhase = _memory.GaitPhase;
            float phaseShift = frame.DeltaTime / math.max(_memory.CyclePeriod, math.EPSILON);
            _memory.GaitPhase = Fraction(previousPhase + phaseShift);

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                if (HasReachedLift(leg, previousPhase, phaseShift))
                    _memory.StateOf(leg).IsWaitingToLift = true;

                if (_memory.StateOf(leg).IsWaitingToLift)
                    LiftIfDue(leg, frame, swingSeconds, liftLeadSeconds);
            }

            if (IsEveryLegParked())
                _memory.IsCycleRunning = false;
        }

        private bool HasReachedLift(int leg, float previousPhase, float phaseShift)
        {
            float gapToLift = Fraction(_memory.PhaseOf(leg) - previousPhase);

            return gapToLift > 0f && gapToLift <= phaseShift;
        }

        // A walking leg waits for its partner to land, so one foot always holds the body.
        private void LiftIfDue(int leg, in FootPlacementFrame frame, float swingSeconds, float liftLeadSeconds)
        {
            ref FootState foot = ref _memory.StateOf(leg);
            bool isPlanted = foot.Mode == FootMode.Planted;
            bool keepsAFootDown = frame.Stride.SwingShare < HALF;
            bool mustWaitForPartner = keepsAFootDown && IsHoldingTheBody(_footLegIndices.PartnerOf(leg)) == false;

            if (isPlanted == false || mustWaitForPartner)
                return;

            foot.IsWaitingToLift = false;
            Footprint footprint = _footprints.FootprintAfter(leg, liftLeadSeconds, frame);

            if (NeedsStep(leg, footprint, frame) == false)
            {
                foot.HasDeclinedLift = true;

                return;
            }

            StartStep(leg, footprint, swingSeconds, frame);
            _memory.GaitPhase = _memory.PhaseOf(leg);
        }

        private void StartCycleIfNeeded(in FootPlacementFrame frame, float swingSeconds, float liftLeadSeconds)
        {
            bool isAnyFootUp = _memory.CountStepping() > 0;

            if (isAnyFootUp)
                return;

            int leader = LeaderOf(frame, liftLeadSeconds, out Footprint footprint);

            if (leader == NO_LEG || IsHoldingTheBody(_footLegIndices.PartnerOf(leader)) == false)
                return;

            StartCycleWith(leader, footprint, swingSeconds, frame);
        }

        private int LeaderOf(in FootPlacementFrame frame, float liftLeadSeconds, out Footprint footprint)
        {
            int preferred = PreferredLeaderOf(frame);
            footprint = default(Footprint);

            if (preferred != NO_LEG && TryFindStep(preferred, frame, liftLeadSeconds, out footprint))
                return preferred;

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                if (leg != preferred && TryFindStep(leg, frame, liftLeadSeconds, out footprint))
                    return leg;
            }

            return NO_LEG;
        }

        // A turning body opens the turn with the foot on that side.
        private int PreferredLeaderOf(in FootPlacementFrame frame)
        {
            if (_memory.PreferredLeader != NO_LEG)
                return _memory.PreferredLeader;

            if (_path.IsTravelling)
                return _leadingLegFinder.LeadingLegOf(_path.Velocity, frame.Rotation);

            bool isTurning = math.abs(_path.TurnRate) > MIN_PACING_TURN_RATE;

            if (isTurning == false)
                return NO_LEG;

            return _path.TurnRate > 0f ? RIGHT : LEFT;
        }

        private bool TryFindStep(int leg, in FootPlacementFrame frame, float liftLeadSeconds, out Footprint footprint)
        {
            footprint = _footprints.FootprintAfter(leg, liftLeadSeconds, frame);

            return NeedsStep(leg, footprint, frame);
        }

        // A leg dragged out of reach, or left below a body that has climbed a step, steps at once whenever its partner
        // can hold the body; of two such legs the one that has stood longer goes first, so they take turns.
        private void LiftStretchedLegIfAny(in FootPlacementFrame frame, float swingSeconds, float liftLeadSeconds)
        {
            int stretched = NO_LEG;
            float longestStanding = float.MinValue;

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                bool isPlanted = _memory.StateOf(leg).Mode == FootMode.Planted;
                bool isPartnerHolding = IsHoldingTheBody(_footLegIndices.PartnerOf(leg));

                if (isPlanted == false || isPartnerHolding == false)
                    continue;

                CharacterProportions body = frame.Pairs[_footLegIndices.PairOf(leg)].Body;
                bool isLeftBehind = _constraints.IsOutOfReach(leg, body) || _constraints.IsBelowTheBody(leg, body, frame.Settings);
                float standingSeconds = _memory.StateOf(leg).SecondsSinceStep;

                if (isLeftBehind && standingSeconds > longestStanding)
                {
                    stretched = leg;
                    longestStanding = standingSeconds;
                }
            }

            if (stretched == NO_LEG)
                return;

            Footprint footprint = _footprints.FootprintAfter(stretched, liftLeadSeconds, frame);
            StartCycleWith(stretched, footprint, swingSeconds, frame);
        }

        private void StartCycleWith(int leader, in Footprint footprint, float swingSeconds, in FootPlacementFrame frame)
        {
            _memory.GaitPhase = _memory.PhaseOf(leader);
            _memory.IsCycleRunning = true;
            _memory.PreferredLeader = NO_LEG;
            ClearLiftChecks();
            StartStep(leader, footprint, swingSeconds, frame);
        }

        private bool NeedsStep(int leg, in Footprint footprint, in FootPlacementFrame frame)
        {
            FootState foot = _memory.StateOf(leg);
            LegAnimationSettings legs = frame.Settings.Legs;
            float3 offset = footprint.Position - foot.Position;
            float drift = math.length(new float2(offset.x, offset.z));
            float yawGap = math.abs(_footMotionMath.WrappedAngle(footprint.Yaw - foot.Yaw));
            float yawLimit = math.radians(_footCadence.FootYawDriftLimitOf(_path.Speed, frame.Settings));
            bool hasDrifted = drift > legs.MinHalfStepLength;
            bool hasTurned = yawGap > yawLimit;
            bool isBelowItsPoint = footprint.Position.y - foot.Position.y > legs.MaxFootRise;
            bool isOutOfReach = _constraints.IsOutOfReach(leg, frame.Pairs[_footLegIndices.PairOf(leg)].Body);

            return hasDrifted || hasTurned || isBelowItsPoint || isOutOfReach;
        }


        private void StartStep(int leg, in Footprint footprint, float swingSeconds, in FootPlacementFrame frame)
        {
            ref FootState foot = ref _memory.StateOf(leg);
            bool isOntoLedge = footprint.Position.y - foot.Rendered.y > frame.Settings.Legs.MaxFootRise;

            if (isOntoLedge)
                _footMotion.StartLedgeStep(ref foot, footprint.Position, footprint.Yaw, swingSeconds, frame.Settings);
            else
                _footMotion.StartStep(ref foot, footprint.Position, footprint.Yaw, swingSeconds, frame.SwingArcHeight);

            foot.SwingFromHome = _footprints.HomeAfter(leg, 0f, frame).Position;
            foot.IsWaitingToLift = false;
            foot.HasDeclinedLift = false;
        }

        // A planted foot holds the body only once it is drawn where it stands; a foot set on a step above the
        // still rising hips hangs below it for a moment.
        private bool IsHoldingTheBody(int leg)
        {
            FootState foot = _memory.StateOf(leg);
            float3 standing = foot.Position + new float3(0f, foot.SettleHeight, 0f);
            bool isPlanted = foot.Mode == FootMode.Planted;

            return isPlanted && math.abs(foot.Rendered.y - standing.y) < STANDING_TOLERANCE;
        }

        private bool IsEveryLegParked()
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                FootState foot = _memory.StateOf(leg);
                bool isParked = foot.Mode == FootMode.Planted && foot.HasDeclinedLift;

                if (isParked == false)
                    return false;
            }

            return true;
        }

        private void ClearLiftChecks()
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                _memory.StateOf(leg).IsWaitingToLift = false;
                _memory.StateOf(leg).HasDeclinedLift = false;
            }
        }

        private float Fraction(float value)
        {
            return value - math.floor(value);
        }
    }
}
