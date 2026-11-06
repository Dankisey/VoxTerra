using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Rig;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal class GroundFootPlacement : FootPlacementScenario
    {
        private const bool IS_GROUNDED_TARGET = true;

        private readonly FootPlacementMemory _memory;
        private readonly FootPairPlacement _placement;
        private readonly IGroundStepper _stepper;
        private readonly FootPlacementConstraints _constraints;
        private readonly FootCadence _footCadence;
        private readonly FootLegIndices _footLegIndices;
        private readonly FootMotion _footMotion;

        public GroundFootPlacement(
            FootPlacementMemory memory,
            FootPairPlacement placement,
            IGroundStepper stepper,
            FootPlacementConstraints constraints,
            FootCadence footCadenceDependency,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            BonePlacement bonePlacementDependency,
            DodgePose dodgePoseDependency
        )
            : base(memory, bonePlacementDependency, dodgePoseDependency)
        {
            _footCadence = footCadenceDependency;
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
            _memory = memory;
            _placement = placement;
            _stepper = stepper;
            _constraints = constraints;
        }

        public override FootPlacementMode Mode => FootPlacementMode.Ground;

        public override void Advance(in FootPlacementFrame frame)
        {
            CharacterAnimationSettings settings = frame.Settings;
            float stoppingSpeed = _footCadence.StoppingSpeedOf(settings);
            bool isMoving = frame.BodySpeed > stoppingSpeed;
            bool wasMoving = frame.PreviousBodySpeed > stoppingSpeed;
            bool hasJustStopped = _memory.WasAirborne == false && isMoving == false && wasMoving;

            LandIfWasAirborne(frame);
            _placement.UpdateLandingTargets(frame);
            _placement.ChaseHoppingPairs(frame, frame.DeltaTime);
            _stepper.Advance(frame, hasJustStopped);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.Render(ref _memory.StateOf(leg));

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.ApplyPitch(ref _memory.StateOf(leg), _memory.PitchFrameOf(leg, frame), frame.DeltaTime, settings);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                SettleIfOnTheBodyGround(leg, frame);

            _constraints.ApplyConstraints(frame.Pairs, frame.Settings);
        }

        // A foot left below a body that has climbed a step keeps its own lower ground until it steps up.
        private void SettleIfOnTheBodyGround(int leg, in FootPlacementFrame frame)
        {
            int pair = _footLegIndices.PairOf(leg);
            CharacterProportions body = frame.Pairs[pair].Body;

            if (_constraints.IsBelowTheBody(leg, body, frame.Settings))
                return;

            _footMotion.SettleOnGround(ref _memory.StateOf(leg), _memory.Pairs[pair].Root, IS_GROUNDED_TARGET, frame.DeltaTime, body, frame.World, frame.Settings);
        }

        protected virtual void LandIfWasAirborne(in FootPlacementFrame frame)
        {
        }
    }
}
