using System;

namespace _Project.Code.Shared.Navigation
{

    public struct PathCosts : IEquatable<PathCosts>
    {

        public const float FORBIDDEN = -1f;

        public float StepUp;

        public float FallPerBlock;

        public float Jump;

        public float ClimbPerBlock;

        public float Water;

        public float WaterEdge;

        public bool Equals(PathCosts other)
        {
            return StepUp == other.StepUp
                && FallPerBlock == other.FallPerBlock
                && Jump == other.Jump
                && ClimbPerBlock == other.ClimbPerBlock
                && Water == other.Water
                && WaterEdge == other.WaterEdge;
        }
    }
}
