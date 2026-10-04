using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Один ход из клетки в соседнюю: куда, каким способом и почём.</summary>
    public struct PathStep
    {
        public int3 To;

        public PathMove Move;

        /// <summary>Длина хода с надбавками; не меньше его длины по прямой.</summary>
        public float Cost;
    }
}
