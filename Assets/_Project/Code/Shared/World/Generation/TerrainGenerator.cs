using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{

    public sealed class TerrainGenerator : IChunkGenerator
    {
        public JobHandle Schedule(int3 chunkCoordinate, int seed, TerrainParams terrain, NativeArray<byte> blocks, JobHandle dependency)
        {
            TerrainGenerationJob job = new TerrainGenerationJob
            {
                ChunkCoordinate = chunkCoordinate,
                Seed = seed,
                Terrain = terrain,
                Blocks = blocks
            };

            return job.Schedule(dependency);
        }
    }
}
