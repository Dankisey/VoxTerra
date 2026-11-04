using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class StepLayoutCalculator
    {
        private readonly FootCadence _footCadence;
        private readonly FootStepper _footStepper;
        public StepLayoutCalculator(FootCadence footCadenceDependency, FootStepper footStepperDependency)
        {
            _footCadence = footCadenceDependency;
            _footStepper = footStepperDependency;
        }

        public StepLayout Of(
            float3 velocity,
            quaternion rotation,
            in CharacterProportions body,
            in StrideShape stride,
            CharacterAnimationSettings settings
        )
        {
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            bool isAtReachLimit = _footCadence.IsGaitAtReachLimit(speed, body, stride, settings);
            bool isCappedDiagonal = isAtReachLimit && _footStepper.IsDiagonalMovement(velocity, rotation);
            bool isSideways = _footStepper.IsSidewaysMovement(velocity, rotation);
            return new StepLayout(isSideways, isCappedDiagonal, isAtReachLimit);
        }
    }
}
