using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Rig;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal class GroundFootPlacement : FootPlacementScenario
    {
        private const bool IS_GROUNDED_TARGET = true;

        private readonly FootPlacementMemory _memory;
        private readonly FootPairPlacement _placement;
        private readonly GaitStepScheduler _scheduler;
        private readonly FootStepPlanner _planner;
        private readonly FootPlacementConstraints _constraints;
        private readonly FootLegIndices _footLegIndices;
        private readonly FootMotion _footMotion;

        public GroundFootPlacement(
            FootPlacementMemory memory,
            FootPairPlacement placement,
            GaitStepScheduler scheduler,
            FootStepPlanner planner,
            FootPlacementConstraints constraints,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            BonePlacement bonePlacementDependency,
            DodgePose dodgePoseDependency
        )
            : base(memory, bonePlacementDependency, dodgePoseDependency)
        {
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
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
                && _scheduler.UpdateStoppingRecovery(justStopped, frame.PreviousBodySpeed, frame.BodyYaw, frame.TimingBody, frame.Stride, settings);

            if (ownsStoppingRecovery == false)
                _planner.RefreshStepTargets(frame, frame.DeltaTime);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.Advance(ref _memory.StateOf(leg), frame.DeltaTime);

            _scheduler.AdvanceGaitPhase(frame.GaitPeriod, frame.DeltaTime);

            if (ownsStoppingRecovery == false)
                _scheduler.StartDueSteps(frame, frame.Velocity, frame.GaitPeriod, frame.DeltaTime);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.Render(ref _memory.StateOf(leg));

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.ApplyPitch(ref _memory.StateOf(leg), _memory.PitchFrameOf(leg, frame), frame.DeltaTime, settings);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.SettleOnGround(ref _memory.StateOf(leg), _memory.Pairs[_footLegIndices.PairOf(leg)].Root, IS_GROUNDED_TARGET, frame.DeltaTime, frame.Pairs[_footLegIndices.PairOf(leg)].Body, frame.World, settings);

            _constraints.ApplyConstraints(frame.Pairs, frame.Settings);
        }

        protected virtual void LandIfWasAirborne(in FootPlacementFrame frame)
        {
        }
    }
}
