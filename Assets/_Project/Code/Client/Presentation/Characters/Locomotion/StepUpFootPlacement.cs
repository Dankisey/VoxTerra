using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Rig;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal sealed class StepUpFootPlacement : FootPlacementScenario
    {
        private readonly FootPlacementMemory _memory;
        private readonly LedgeFootPlacement _ledge;
        private readonly FootPlacementConstraints _constraints;
        private readonly FootMotion _footMotion;

        public StepUpFootPlacement(FootPlacementMemory memory, LedgeFootPlacement ledge, FootPlacementConstraints constraints,
            FootMotion footMotionDependency,
            BonePlacement bonePlacementDependency,
            DodgePose dodgePoseDependency
        )
            : base(memory, bonePlacementDependency, dodgePoseDependency)
        {
            _footMotion = footMotionDependency;
            _memory = memory;
            _ledge = ledge;
            _constraints = constraints;
        }

        public override FootPlacementMode Mode => FootPlacementMode.StepUp;

        public override void Advance(in FootPlacementFrame frame)
        {
            _memory.WasAirborne = false;
            _memory.IsStoppingRecovery = false;

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.Advance(ref _memory.StateOf(leg), frame.DeltaTime);

            _ledge.StartTrailingLedgeStepWhenDue(frame, frame.Root);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.Render(ref _memory.StateOf(leg));

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.ApplyPitch(ref _memory.StateOf(leg), _memory.PitchFrameOf(leg, frame), frame.DeltaTime, frame.Settings);

            _constraints.ApplyConstraints(frame.Pairs, frame.Settings);
        }
    }
}
