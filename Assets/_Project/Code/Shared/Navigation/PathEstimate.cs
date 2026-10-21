using _Project.Code.Shared.World.Chunks;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{

    public struct PathEstimate
    {
        private const float DIAGONAL_EXTRA = 1.4142135f - 1f;

        public int3 GuideCell;

        public bool HasCorridor;

        public bool HasFlightMoves;
        public bool UsesAxisFlightMoves;

        public PathCorridorSearch Corridor;

        public ChunkBlockReader Blocks;

        public PathGraphView Graph;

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

            return UsesAxisFlightMoves
                ? math.csum(distance)
                : math.max(distance.x, distance.z) + DIAGONAL_EXTRA * math.min(distance.x, distance.z) + distance.y;
        }
    }
}
