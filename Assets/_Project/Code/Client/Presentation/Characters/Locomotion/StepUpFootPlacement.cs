namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <summary>Перенос на найденный уступ; задняя стопа следует за ведущей.</summary>
    internal sealed class StepUpFootPlacement : FootPlacementScenario
    {
        private readonly FootPlacementMemory _memory;
        private readonly LedgeFootPlacement _ledge;
        private readonly FootPlacementConstraints _constraints;

        public StepUpFootPlacement(FootPlacementMemory memory, LedgeFootPlacement ledge, FootPlacementConstraints constraints)
            : base(memory)
        {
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
                FootMotion.Advance(ref _memory.StateOf(leg), frame.DeltaTime);

            _ledge.StartTrailingLedgeStepWhenDue(frame, frame.Root);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                FootMotion.Render(ref _memory.StateOf(leg));

            for (int leg = 0; leg < _memory.LegCount; leg++)
                FootMotion.ApplyPitch(ref _memory.StateOf(leg), frame.DeltaTime, frame.Settings);

            _constraints.ApplyConstraints(frame.Pairs, frame.Settings);
        }
    }
}
