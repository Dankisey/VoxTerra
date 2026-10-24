using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public readonly struct StepLayout
    {
        internal StepLayout(bool isSideways, bool isCappedDiagonal, bool isAtReachLimit)
        {
            IsSideways = isSideways;
            IsCappedDiagonal = isCappedDiagonal;
            IsAtReachLimit = isAtReachLimit;
        }

        public bool IsSideways { get; }

        public bool IsCappedDiagonal { get; }

        public bool IsAtReachLimit { get; }

        public bool KeepsBesidePartner => IsSideways == false && IsCappedDiagonal == false;

        public StepLayout WithoutDiagonalSplit()
        {
            return new StepLayout(IsSideways, false, IsAtReachLimit);
        }
    }
}
