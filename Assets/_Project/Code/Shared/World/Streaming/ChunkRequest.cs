using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>
    /// Требование к одному чанку: он обязан быть резидентен, и, возможно, ему нужен меш.
    /// </summary>
    /// <remarks>
    /// Приоритет — квадрат расстояния до ближайшего центра в чанках, а не само расстояние:
    /// корень тут не нужен ни для сортировки, ни для сравнения с радиусом, а считается
    /// приоритет для нескольких тысяч чанков на каждый пересчёт.
    ///
    /// Нужен ли меш — решает политика, а не конвейер: у выделенного сервера мешей нет
    /// вовсе, а подземные чанки мешируются в меньшем радиусе, чем грузятся.
    /// </remarks>
    public readonly struct ChunkRequest
    {
        public readonly int3 Coordinate;
        public readonly int Priority;
        public readonly bool NeedsMesh;

        /// <summary>Нужен ли чанку граф связности: только в радиусе серверных центров.</summary>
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
