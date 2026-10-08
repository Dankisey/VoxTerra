using _Project.Code.Shared.World.Chunks;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Оценка остатка пути: наземная прямая/коридор графа либо нижняя граница доступных воздушных ходов.</summary>
    /// <remarks>
    /// В коридоре оценка — расстояние до следующей области коридора и путь от неё до конца: поиск тянется
    /// вдоль обхода, а не в стену, за которой цель. Вне коридора к оценке прибавляется вся его длина, чтобы
    /// клетки в стороне просматривались только тогда, когда в коридоре прохода не нашлось. Такая оценка
    /// не гарантирует самого короткого пути — для зверей это допустимо.
    /// </remarks>
    public struct PathEstimate
    {
        private const float DIAGONAL_EXTRA = 1.4142135f - 1f;

        /// <summary>К чему тянет оценка без коридора: цель или ближайшая клетка следа вожака.</summary>
        public int3 GuideCell;

        public bool HasCorridor;

        public bool HasFlightMoves;
        public bool UsesAxisFlightMoves;

        /// <summary>Поиск по графу, оставивший коридор: по нему клетка узнаёт свою область.</summary>
        public PathCorridorSearch Corridor;

        public ChunkBlockReader Blocks;

        public PathGraphView Graph;

        /// <summary>Прибавка вне коридора — вся его длина.</summary>
        public float OffCorridorExtra;

        public float Of(int3 cell)
        {
            if (HasCorridor == false)
                return DistanceToGuide(cell);

            float4 next = default(float4);
            bool isInCorridor = Corridor.TryGetRegionKey(Blocks, Graph, cell, out int3 region)
                && Corridor.Corridor.TryGetValue(region, out next);

            if (isInCorridor)
                return math.distance(cell, next.xyz) + next.w;

            return OffCorridorExtra + math.distance(cell, GuideCell);
        }

        private float DistanceToGuide(int3 cell)
        {
            if (HasFlightMoves == false)
                return math.distance(cell, GuideCell);

            float3 distance = math.abs((float3)(cell - GuideCell));

            // Это нижняя граница для реальных ходов: шесть осей либо восемь XZ-ходов + вертикаль.
            // Евклидова оценка раскрывала лишний объём и тратила геометрический бюджет у маленькой стены.
            return UsesAxisFlightMoves
                ? math.csum(distance)
                : math.max(distance.x, distance.z) + DIAGONAL_EXTRA * math.min(distance.x, distance.z) + distance.y;
        }
    }
}
