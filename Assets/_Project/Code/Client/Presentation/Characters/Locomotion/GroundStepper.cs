using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    // All legs follow one cycle, each lifting at its own share of it. A leg lifts when the cycle reaches it and lands
    // where its home under its girdle will be in the middle of its next support, aimed again on every frame of the swing.
    // A leg with nowhere to go stays parked; the cycle stops once every leg is parked.
    internal sealed class GroundStepper
    {
        private const int NO_LEG = -1;
        private const int FIRST_LEG = 0;
        private const bool KEEPS_A_FOOT_DOWN = true;
        private const bool SETS_THE_BEAT = true;
        private const bool KEEPS_THE_BEAT = false;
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

        public GroundStepper(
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

        // A new gait takes over when the cycle next reaches the first leg, so the legs keep their rhythm;
        // a standing body takes it at once.
        public void ChooseGait(float bodySpeed)
        {
            if (_memory.Gaits == null)
                return;

            _memory.WantedGaitIndex = _memory.Gaits.Select(_memory.WantedGaitIndex, bodySpeed);

            if (_memory.IsCycleRunning == false)
                _memory.GaitIndex = _memory.WantedGaitIndex;
        }

        public void RestartFrom(int leg)
        {
            _memory.IsCycleRunning = false;
            _memory.PreferredLeader = leg;
            ClearLiftChecks();

            for (int other = 0; other < _memory.LegCount; other++)
                _memory.StateOf(other).IsAwaitingFirstStep = false;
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
            _constraints.KeepPawOrder(leg, frame.Rotation, frame.Pairs);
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
            bool isSwitchingGait = _memory.WantedGaitIndex != _memory.GaitIndex && HasReachedLift(FIRST_LEG, previousPhase, phaseShift);

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                if (HasReachedLift(leg, previousPhase, phaseShift))
                    _memory.StateOf(leg).IsWaitingToLift = true;
            }

            if (isSwitchingGait)
                previousPhase = SwitchGaitAfterItsLastLifts(previousPhase, phaseShift, frame, swingSeconds, liftLeadSeconds);

            _memory.GaitPhase = Fraction(previousPhase + phaseShift);

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                if (_memory.StateOf(leg).IsWaitingToLift)
                    LiftIfDue(leg, frame, swingSeconds, liftLeadSeconds, SETS_THE_BEAT);
            }

            if (IsEveryLegParked())
                _memory.IsCycleRunning = false;
        }

        // The legs due on the old gait lift on its beat, then the new gait takes over with the cycle shifted so the first leg
        // still lifts on this frame. No leg stands longer than a stride: a leg the new gait moves later has just stepped, and
        // a leg it moves earlier waits for room within the legs-in-air limit.
        private float SwitchGaitAfterItsLastLifts(float previousPhase, float phaseShift, in FootPlacementFrame frame, float swingSeconds, float liftLeadSeconds)
        {
            LiftWaitingLegsOnTheOldBeat(frame, swingSeconds, liftLeadSeconds);

            float gapToLift = Fraction(_memory.PhaseOf(FIRST_LEG) - previousPhase);
            _memory.GaitIndex = _memory.WantedGaitIndex;
            float shiftedPhase = Fraction(_memory.PhaseOf(FIRST_LEG) - gapToLift);

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                bool isPlanted = _memory.StateOf(leg).Mode == FootMode.Planted;

                if (isPlanted && HasReachedLift(leg, shiftedPhase, phaseShift))
                    _memory.StateOf(leg).IsWaitingToLift = true;
            }

            return shiftedPhase;
        }

        // A leg that cannot lift on the old beat gives up that turn; the new gait gives it the next one.
        private void LiftWaitingLegsOnTheOldBeat(in FootPlacementFrame frame, float swingSeconds, float liftLeadSeconds)
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                if (_memory.StateOf(leg).IsWaitingToLift == false)
                    continue;

                LiftIfDue(leg, frame, swingSeconds, liftLeadSeconds, KEEPS_THE_BEAT);
                _memory.StateOf(leg).IsWaitingToLift = false;
            }
        }

        private bool HasReachedLift(int leg, float previousPhase, float phaseShift)
        {
            float gapToLift = Fraction(_memory.PhaseOf(leg) - previousPhase);

            return gapToLift > 0f && gapToLift <= phaseShift;
        }

        // A leg waits while lifting it would leave too few legs holding the body: a walking biped keeps one foot down.
        // A late leg sets the beat for the others, so they keep their places in the cycle relative to it.
        private void LiftIfDue(int leg, in FootPlacementFrame frame, float swingSeconds, float liftLeadSeconds, bool setsTheBeat)
        {
            ref FootState foot = ref _memory.StateOf(leg);
            bool isPlanted = foot.Mode == FootMode.Planted;
            bool keepsAFootDown = frame.Stride.SwingShare < HALF;

            if (isPlanted == false || CanLift(leg, keepsAFootDown) == false)
                return;

            foot.IsWaitingToLift = false;
            Footprint footprint = _footprints.FootprintAfter(leg, liftLeadSeconds, frame);

            if (NeedsStep(leg, footprint, frame) == false)
            {
                foot.HasDeclinedLift = true;

                return;
            }

            StartStep(leg, footprint, swingSeconds, frame);

            if (setsTheBeat)
                _memory.GaitPhase = _memory.PhaseOf(leg);
        }

        private void StartCycleIfNeeded(in FootPlacementFrame frame, float swingSeconds, float liftLeadSeconds)
        {
            bool isAnyFootUp = _memory.CountStepping() > 0;

            if (isAnyFootUp)
                return;

            int leader = LeaderOf(frame, liftLeadSeconds, out Footprint footprint);

            if (leader == NO_LEG || CanLift(leader, KEEPS_A_FOOT_DOWN) == false)
                return;

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _memory.StateOf(leg).IsAwaitingFirstStep = true;

            StartCycleWith(leader, footprint, swingSeconds, liftLeadSeconds, frame);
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
            bool isPlanted = _memory.StateOf(leg).Mode == FootMode.Planted;

            return isPlanted && NeedsStep(leg, footprint, frame);
        }

        // A leg dragged out of reach, or one setting off that will be before the cycle reaches it, or one left below a body
        // that has climbed a step, steps at once whenever another leg holds the body, past the gait's limit of legs in the air:
        // dragging a planted foot looks worse. Of several such legs the one that has stood longer goes first.
        private void LiftStretchedLegIfAny(in FootPlacementFrame frame, float swingSeconds, float liftLeadSeconds)
        {
            int stretched = NO_LEG;
            float longestStanding = float.MinValue;

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                bool isPlanted = _memory.StateOf(leg).Mode == FootMode.Planted;

                if (isPlanted == false || IsAnotherLegHoldingTheBody(leg) == false)
                    continue;

                CharacterProportions body = frame.Pairs[_footLegIndices.PairOf(leg)].Body;
                bool isLeftBehind = _constraints.IsOutOfReach(leg, body)
                    || CannotWaitForItsTurn(leg, frame)
                    || _constraints.IsBelowTheBody(leg, body, frame.Settings);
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
            StartCycleWith(stretched, footprint, swingSeconds, liftLeadSeconds, frame);
        }

        // A cycle restarted by the first leg's group is the same moment as the cycle reaching the first leg, so a wanted gait
        // takes over there too, after the leader's mates on the old gait.
        private void StartCycleWith(int leader, in Footprint footprint, float swingSeconds, float liftLeadSeconds, in FootPlacementFrame frame)
        {
            bool isSwitchingGait = _memory.WantedGaitIndex != _memory.GaitIndex && _memory.PhaseOf(leader) == _memory.PhaseOf(FIRST_LEG);

            _memory.GaitPhase = _memory.PhaseOf(leader);
            _memory.IsCycleRunning = true;
            _memory.PreferredLeader = NO_LEG;
            ClearLiftChecks();
            StartStep(leader, footprint, swingSeconds, frame);
            QueuePhaseMatesOf(leader);

            if (isSwitchingGait == false)
                return;

            LiftWaitingLegsOnTheOldBeat(frame, swingSeconds, liftLeadSeconds);
            _memory.GaitIndex = _memory.WantedGaitIndex;
            _memory.GaitPhase = _memory.PhaseOf(leader);
            QueuePhaseMatesOf(leader);
        }

        // Legs that share the leader's place in the cycle lift with it, so a trotting diagonal or a bounding girdle stays together.
        private void QueuePhaseMatesOf(int leader)
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                bool isMate = leg != leader && _memory.PhaseOf(leg) == _memory.PhaseOf(leader);
                bool isPlanted = _memory.StateOf(leg).Mode == FootMode.Planted;

                if (isMate && isPlanted)
                    _memory.StateOf(leg).IsWaitingToLift = true;
            }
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
            foot.IsAwaitingFirstStep = false;
            _constraints.KeepPawOrder(leg, frame.Rotation, frame.Pairs);
        }

        // A gait keeps only so many legs off the ground; a leg that does not hold the body yet counts as one of them.
        // Legs of a hopping girdle are busy with their own hop.
        private bool CanLift(int leg, bool keepsAFootDown)
        {
            int legsOff = 0;

            for (int other = 0; other < _memory.LegCount; other++)
            {
                bool isElsewhere = other == leg || IsHopping(other);

                if (isElsewhere == false && IsHoldingTheBody(other) == false)
                    legsOff++;
            }

            return legsOff < _memory.MaxLegsInAir(keepsAFootDown);
        }

        private bool IsAnotherLegHoldingTheBody(int leg)
        {
            for (int other = 0; other < _memory.LegCount; other++)
            {
                bool isHolding = other != leg && IsHopping(other) == false && IsHoldingTheBody(other);

                if (isHolding)
                    return true;
            }

            return false;
        }

        // A body setting off from a standstill finds its legs at home, short of where a full stride needs them.
        private bool CannotWaitForItsTurn(int leg, in FootPlacementFrame frame)
        {
            if (_memory.StateOf(leg).IsAwaitingFirstStep == false)
                return false;

            int pair = _footLegIndices.PairOf(leg);
            float secondsToTurn = Fraction(_memory.PhaseOf(leg) - _memory.GaitPhase) * _memory.CyclePeriod;
            float3 hipAtTurn = _memory.Pairs[pair].Hip + _path.ShiftOver(secondsToTurn, frame.Settings.Legs);

            return _footMotion.IsOutOfReach(_memory.StateOf(leg), hipAtTurn, frame.Rotation, frame.Pairs[pair].Body);
        }

        private bool IsHopping(int leg)
        {
            return _memory.Pairs[_footLegIndices.PairOf(leg)].IsHopping;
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

                if (isParked == false && IsHopping(leg) == false)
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
