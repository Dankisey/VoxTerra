using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Rig;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal sealed class LandingFootPlacement : GroundFootPlacement
    {
        private readonly FootPlacementMemory _memory;
        private readonly IGroundStepper _stepper;
        private readonly LeadingLegFinder _leadingLegFinder;
        private readonly FootMotion _footMotion;

        public LandingFootPlacement(
            FootPlacementMemory memory,
            FootPairPlacement placement,
            IGroundStepper stepper,
            LeadingLegFinder leadingLegFinder,
            FootPlacementConstraints constraints,
            FootCadence footCadenceDependency,
            FootMotion footMotionDependency,
            FootLegIndices footLegIndicesDependency,
            BonePlacement bonePlacementDependency,
            DodgePose dodgePoseDependency
        )
            : base(memory, placement, stepper, constraints,
            footCadenceDependency,
            footLegIndicesDependency,
            footMotionDependency,
            bonePlacementDependency,
            dodgePoseDependency
        )
        {
            _footMotion = footMotionDependency;
            _memory = memory;
            _stepper = stepper;
            _leadingLegFinder = leadingLegFinder;
        }

        public override FootPlacementMode Mode => FootPlacementMode.Landing;

        protected override void LandIfWasAirborne(in FootPlacementFrame frame)
        {
            if (_memory.WasAirborne == false)
                return;

            _memory.WasAirborne = false;
            _memory.IsStoppingRecovery = false;

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.StartLanding(ref _memory.StateOf(leg), _memory.HomeOf(leg), frame.BodyYaw, frame.SwingSeconds);

            _stepper.RestartFrom(_leadingLegFinder.LeadingLegOf(frame.Velocity, frame.Rotation));
        }
    }
}
