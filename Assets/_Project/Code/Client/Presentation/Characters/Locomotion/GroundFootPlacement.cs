namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <summary>Наземный порядок стадий общий для походки и посадки; очередь работает уже в кадре касания.</summary>
    internal class GroundFootPlacement : FootPlacementScenario
    {
        private const bool IS_GROUNDED_TARGET = true;

        private readonly FootPlacementMemory _memory;
        private readonly FootPairPlacement _placement;
        private readonly GaitStepScheduler _scheduler;
        private readonly FootStepPlanner _planner;
        private readonly FootPlacementConstraints _constraints;

        public GroundFootPlacement(
            FootPlacementMemory memory,
            FootPairPlacement placement,
            GaitStepScheduler scheduler,
            FootStepPlanner planner,
            FootPlacementConstraints constraints
        )
            : base(memory)
        {
            _memory = memory;
            _placement = placement;
            _scheduler = scheduler;
            _planner = planner;
            _constraints = constraints;
        }

        public override FootPlacementMode Mode => FootPlacementMode.Ground;

        public override void Advance(in FootPlacementFrame frame)
        {
            CharacterAnimationSettings settings = frame.Settings;
            float stoppingSpeed = settings.Legs.MinHalfStepLength * settings.Legs.MinStepsPerSecond;
            bool isMoving = frame.BodySpeed > stoppingSpeed;
            bool wasMoving = frame.PreviousBodySpeed > stoppingSpeed;
            bool justStopped = _memory.WasAirborne == false && isMoving == false && wasMoving;

            LandIfWasAirborne(frame);
            _placement.UpdateLandingTargets(frame);
            _placement.ChaseHoppingPairs(frame, frame.DeltaTime);

            if (isMoving)
                _memory.IsStoppingRecovery = false;

            bool ownsStoppingRecovery = isMoving == false
                && _scheduler.UpdateStoppingRecovery(justStopped, frame.PreviousBodySpeed, frame.BodyYaw, frame.TimingBody, frame.SwingShare, settings);

            if (ownsStoppingRecovery == false)
                _planner.RefreshStepTargets(frame, frame.DeltaTime);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                FootMotion.Advance(ref _memory.StateOf(leg), frame.DeltaTime);

            _scheduler.AdvanceGaitPhase(frame.GaitPeriod, frame.DeltaTime);

            if (ownsStoppingRecovery == false)
                _scheduler.StartDueSteps(frame, frame.Velocity, frame.GaitPeriod, frame.DeltaTime);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                FootMotion.Render(ref _memory.StateOf(leg));

            for (int leg = 0; leg < _memory.LegCount; leg++)
                FootMotion.ApplyPitch(ref _memory.StateOf(leg), frame.DeltaTime, settings);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                FootMotion.SettleOnGround(ref _memory.StateOf(leg), _memory.Pairs[FootLegIndices.PairOf(leg)].Root, IS_GROUNDED_TARGET, frame.DeltaTime, frame.Pairs[FootLegIndices.PairOf(leg)].Body, frame.World, settings);

            _constraints.ApplyConstraints(frame.Pairs, frame.Settings);
        }

        protected virtual void LandIfWasAirborne(in FootPlacementFrame frame)
        {
        }
    }
}
