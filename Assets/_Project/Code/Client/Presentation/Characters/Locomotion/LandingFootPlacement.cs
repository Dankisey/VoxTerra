namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <summary>Посадка начинает перенос к домам и сразу продолжает общий наземный кадр.</summary>
    internal sealed class LandingFootPlacement : GroundFootPlacement
    {
        private readonly FootPlacementMemory _memory;
        private readonly GaitStepScheduler _scheduler;

        public LandingFootPlacement(
            FootPlacementMemory memory,
            FootPairPlacement placement,
            GaitStepScheduler scheduler,
            FootStepPlanner planner,
            FootPlacementConstraints constraints
        )
            : base(memory, placement, scheduler, planner, constraints)
        {
            _memory = memory;
            _scheduler = scheduler;
        }

        public override FootPlacementMode Mode => FootPlacementMode.Landing;

        /// <remarks>Режим воздуха снимается сразу, а стопы доезжают до земли переносом: по близости к дому на бегу он бы не снялся.</remarks>
        protected override void LandIfWasAirborne(in FootPlacementFrame frame)
        {
            if (_memory.WasAirborne == false)
                return;

            _memory.WasAirborne = false;
            _memory.IsStoppingRecovery = false;

            for (int leg = 0; leg < _memory.LegCount; leg++)
                FootMotion.StartLanding(ref _memory.StateOf(leg), _memory.HomeOf(leg), frame.BodyYaw, frame.SwingSeconds);

            _scheduler.BeginStepSequence(_scheduler.LeadingLegOf(frame.Velocity, frame.Rotation));
        }
    }
}
