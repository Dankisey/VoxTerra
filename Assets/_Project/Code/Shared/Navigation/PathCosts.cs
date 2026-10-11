using System;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Надбавки к цене пути сверх пройденных метров.</summary>
    public struct PathCosts : IEquatable<PathCosts>
    {
        /// <summary>Отрицательная цена клетки — туда нельзя.</summary>
        public const float FORBIDDEN = -1f;

        public float StepUp;

        public float FallPerBlock;

        public float Jump;

        public float ClimbPerBlock;

        /// <summary>За клетку, где ступни в воде.</summary>
        public float Water;

        /// <summary>За сухую клетку рядом с водой.</summary>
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
