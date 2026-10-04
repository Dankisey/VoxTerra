using _Project.Code.Shared.World.Chunks;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Оценка остатка пути от клетки: по прямой к ориентиру или вдоль коридора графа.</summary>
    /// <remarks>
    /// В коридоре оценка — расстояние до следующей области коридора и путь от неё до конца: поиск тянется
    /// вдоль обхода, а не в стену, за которой цель. Вне коридора к оценке прибавляется вся его длина, чтобы
    /// клетки в стороне просматривались только тогда, когда в коридоре прохода не нашлось. Такая оценка
    /// не гарантирует самого короткого пути — для зверей это допустимо.
    /// </remarks>
    public struct PathEstimate
    {
        /// <summary>К чему тянет оценка без коридора: цель или ближайшая клетка следа вожака.</summary>
        public int3 GuideCell;

        public bool HasCorridor;

        /// <summary>Поиск по графу, оставивший коридор: по нему клетка узнаёт свою область.</summary>
        public PathCorridorSearch Corridor;

        public ChunkBlockReader Blocks;

        public PathGraphView Graph;

        /// <summary>Прибавка вне коридора — вся его длина.</summary>
        public float OffCorridorExtra;

        public float Of(int3 cell)
        {
            if (HasCorridor == false)
                return math.distance(cell, GuideCell);

            float4 next = default(float4);
            bool isInCorridor = Corridor.TryGetRegionKey(Blocks, Graph, cell, out int3 region)
                && Corridor.Corridor.TryGetValue(region, out next);

            if (isInCorridor)
                return math.distance(cell, next.xyz) + next.w;

            return OffCorridorExtra + math.distance(cell, GuideCell);
        }
    }
}
