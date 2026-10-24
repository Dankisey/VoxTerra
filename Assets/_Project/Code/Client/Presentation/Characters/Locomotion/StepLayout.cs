using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public readonly struct StepLayout
    {
        private StepLayout(bool isSideways, bool isCappedDiagonal, bool isAtReachLimit)
        {
            IsSideways = isSideways;
            IsCappedDiagonal = isCappedDiagonal;
            IsAtReachLimit = isAtReachLimit;
        }

        public bool IsSideways { get; }

        public bool IsCappedDiagonal { get; }

        public bool IsAtReachLimit { get; }

        public bool KeepsBesidePartner => IsSideways == false && IsCappedDiagonal == false;

        public static StepLayout Of(
            float3 velocity,
            quaternion rotation,
            in CharacterProportions body,
            float swingShare,
            CharacterAnimationSettings settings
        )
        {
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            bool isAtReachLimit = FootStepper.IsGaitAtReachLimit(speed, body, swingShare, settings);
            bool isCappedDiagonal = isAtReachLimit && FootStepper.IsDiagonalMovement(velocity, rotation);
            bool isSideways = FootStepper.IsSidewaysMovement(velocity, rotation);

            return new StepLayout(isSideways, isCappedDiagonal, isAtReachLimit);
        }

        public StepLayout WithoutDiagonalSplit()
        {
            return new StepLayout(IsSideways, false, IsAtReachLimit);
        }
    }
}
