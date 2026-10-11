using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>Чанк обязан быть резидентен; меш и граф — по флагам.</summary>
    /// <remarks>
    /// Приоритет — квадрат расстояния до ближайшего центра в чанках: корень не нужен ни сортировке,
    /// ни сравнению с радиусом, а считается приоритет для тысяч чанков на каждый пересчёт.
    /// </remarks>
    public readonly struct ChunkRequest
    {
        public readonly int3 Coordinate;
        public readonly int Priority;
        public readonly bool NeedsMesh;

        /// <summary>Только в радиусе серверных центров.</summary>
        public readonly bool NeedsPathGraph;

        public ChunkRequest(int3 coordinate, int priority, bool needsMesh, bool needsPathGraph)
        {
            Coordinate = coordinate;
            Priority = priority;
            NeedsMesh = needsMesh;
            NeedsPathGraph = needsPathGraph;
        }
    }
}
