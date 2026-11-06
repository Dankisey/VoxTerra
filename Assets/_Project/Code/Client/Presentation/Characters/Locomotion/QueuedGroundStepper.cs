namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    // Legs of creature gaits take turns from a queue and step once they drift from home.
    internal sealed class QueuedGroundStepper : IGroundStepper
    {
        private readonly FootPlacementMemory _memory;
        private readonly GaitStepScheduler _scheduler;
        private readonly FootStepPlanner _planner;
        private readonly FootCadence _footCadence;
        private readonly FootMotion _footMotion;

        public QueuedGroundStepper(FootPlacementMemory memory, GaitStepScheduler scheduler, FootStepPlanner planner,
            FootCadence footCadenceDependency,
            FootMotion footMotionDependency
        )
        {
            _footCadence = footCadenceDependency;
            _footMotion = footMotionDependency;
            _memory = memory;
            _scheduler = scheduler;
            _planner = planner;
        }

        public void Advance(in FootPlacementFrame frame, bool hasJustStopped)
        {
            CharacterAnimationSettings settings = frame.Settings;
            bool isMoving = frame.BodySpeed > _footCadence.StoppingSpeedOf(settings);

            if (isMoving)
                _memory.IsStoppingRecovery = false;

            bool ownsStoppingRecovery = isMoving == false
                && _scheduler.UpdateStoppingRecovery(hasJustStopped, frame.PreviousBodySpeed, frame.BodyYaw, frame.TimingBody, frame.Stride, settings);

            if (ownsStoppingRecovery == false)
                _planner.RefreshStepTargets(frame, frame.DeltaTime);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.Advance(ref _memory.StateOf(leg), frame.DeltaTime);

            _scheduler.AdvanceGaitPhase(frame.GaitPeriod, frame.DeltaTime);

            if (ownsStoppingRecovery == false)
                _scheduler.StartDueSteps(frame, frame.Velocity, frame.GaitPeriod, frame.DeltaTime);
        }

        public void RestartFrom(int leg)
        {
            _scheduler.BeginStepSequence(leg);
        }

        public void Reset()
        {
            _scheduler.ResetStepSequence();
        }
    }
}
