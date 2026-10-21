using System;
using System.Collections.Generic;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{

    public sealed class ChunkResidencyPolicy
    {

        private const int UNDERGROUND_MARGIN = 16;

        private const int SURFACE_CACHE_CAPACITY = 8192;

        private static readonly int[] SamplePositions = { 0, 8, 16, 24, WorldConstants.CHUNK_SIZE - 1 };

        private static readonly Comparison<ChunkRequest> ByPriority =
            (first, second) => first.Priority.CompareTo(second.Priority);

        private readonly Dictionary<int3, ChunkRequest> _requestByChunk = new Dictionary<int3, ChunkRequest>();
        private readonly List<ChunkRequest> _requests = new List<ChunkRequest>();
        private readonly Dictionary<int2, int> _minimumSurfaceByColumn = new Dictionary<int2, int>();

        private int _cachedSeed;
        private bool _hasCachedSeed;

        public IReadOnlyList<ChunkRequest> Requests => _requests;

        public static bool IsUnderground(int3 chunkCoordinate, int seed, TerrainParams terrain)
        {
            int3 origin = ChunkCoordinates.ToWorldOrigin(chunkCoordinate);

            return IsBelowSurface(origin.y, MinimumSurfaceHeightOf(origin.xz, seed, terrain));
        }

        public bool Contains(int3 chunkCoordinate)
        {
            return _requestByChunk.ContainsKey(chunkCoordinate);
        }

        public bool TryGet(int3 chunkCoordinate, out ChunkRequest request)
        {
            return _requestByChunk.TryGetValue(chunkCoordinate, out request);
        }

        public void Rebuild(IReadOnlyList<ResidencyCenter> centers, int undergroundMeshRadiusChunks, int seed, TerrainParams terrain)
        {
            _requestByChunk.Clear();
            _requests.Clear();

            for (int i = 0; i < centers.Count; i++)
                AddAround(centers[i], undergroundMeshRadiusChunks, seed, terrain);

            _requests.AddRange(_requestByChunk.Values);
            _requests.Sort(ByPriority);
        }

        private static bool IsBelowSurface(int chunkOriginY, int minimumSurfaceHeight)
        {
            int top = chunkOriginY + WorldConstants.CHUNK_SIZE;

            return top < minimumSurfaceHeight - UNDERGROUND_MARGIN;
        }

        private static int MinimumSurfaceHeightOf(int2 chunkOriginXZ, int seed, TerrainParams terrain)
        {
            int minimum = int.MaxValue;

            for (int sampleX = 0; sampleX < SamplePositions.Length; sampleX++)
            {
                for (int sampleZ = 0; sampleZ < SamplePositions.Length; sampleZ++)
                {
                    float2 column = new float2(
                        chunkOriginXZ.x + SamplePositions[sampleX],
                        chunkOriginXZ.y + SamplePositions[sampleZ]
                    );

                    minimum = math.min(minimum, TerrainShape.SurfaceHeight(column, seed, terrain));
                }
            }

            return minimum;
        }

        private void AddAround(ResidencyCenter center, int undergroundMeshRadiusChunks, int seed, TerrainParams terrain)
        {
            int radius = center.RadiusChunks;

            for (int offsetX = -radius; offsetX <= radius; offsetX++)
            {
                for (int offsetZ = -radius; offsetZ <= radius; offsetZ++)
                {
                    int2 column = center.ChunkCoordinate.xz + new int2(offsetX, offsetZ);
                    int horizontalDistance = offsetX * offsetX + offsetZ * offsetZ;
                    bool isInsideUndergroundMeshRadius = center.RequiresMesh
                        && horizontalDistance <= undergroundMeshRadiusChunks * undergroundMeshRadiusChunks;

                    AddColumn(center, column, horizontalDistance, isInsideUndergroundMeshRadius, seed, terrain);
                }
            }
        }

        private void AddColumn(
            ResidencyCenter center,
            int2 column,
            int horizontalDistance,
            bool isInsideUndergroundMeshRadius,
            int seed,
            TerrainParams terrain
        )
        {
            for (int y = 0; y < WorldConstants.WORLD_HEIGHT_CHUNKS; y++)
            {
                int3 coordinate = new int3(column.x, y, column.y);
                int verticalDistance = y - center.ChunkCoordinate.y;
                int priority = horizontalDistance + verticalDistance * verticalDistance;
                bool needsMesh = center.RequiresMesh
                    && (isInsideUndergroundMeshRadius || IsUndergroundCached(coordinate, seed, terrain) == false);

                Merge(new ChunkRequest(coordinate, priority, needsMesh, center.RequiresPathGraph));
            }
        }

        private bool IsUndergroundCached(int3 chunkCoordinate, int seed, TerrainParams terrain)
        {
            int3 origin = ChunkCoordinates.ToWorldOrigin(chunkCoordinate);

            return IsBelowSurface(origin.y, CachedMinimumSurfaceOf(origin.xz, seed, terrain));
        }

        private int CachedMinimumSurfaceOf(int2 chunkOriginXZ, int seed, TerrainParams terrain)
        {
            bool isCacheStale = _hasCachedSeed == false
                || _cachedSeed != seed
                || _minimumSurfaceByColumn.Count >= SURFACE_CACHE_CAPACITY;

            if (isCacheStale)
            {
                _minimumSurfaceByColumn.Clear();
                _cachedSeed = seed;
                _hasCachedSeed = true;
            }

            if (_minimumSurfaceByColumn.TryGetValue(chunkOriginXZ, out int minimum))
                return minimum;

            minimum = MinimumSurfaceHeightOf(chunkOriginXZ, seed, terrain);
            _minimumSurfaceByColumn.Add(chunkOriginXZ, minimum);

            return minimum;
        }

        private void Merge(ChunkRequest request)
        {
            if (_requestByChunk.TryGetValue(request.Coordinate, out ChunkRequest existing) == false)
            {
                _requestByChunk.Add(request.Coordinate, request);

                return;
            }

            _requestByChunk[request.Coordinate] = new ChunkRequest(
                request.Coordinate,
                math.min(existing.Priority, request.Priority),
                existing.NeedsMesh || request.NeedsMesh,
                existing.NeedsPathGraph || request.NeedsPathGraph
            );
        }
    }
}
