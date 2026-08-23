using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>
    /// Основной генератор мира: холмистый рельеф из сложения октав симплекс-шума.
    /// </summary>
    public sealed class TerrainGenerator : IChunkGenerator
    {
        private readonly int _seed;

        public TerrainGenerator(WorldSettings settings)
        {
            _seed = settings.Seed;
        }

        public JobHandle Schedule(int3 chunkCoordinate, NativeArray<byte> blocks, JobHandle dependency)
        {
            TerrainGenerationJob job = new TerrainGenerationJob
            {
                ChunkCoordinate = chunkCoordinate,
                Seed = _seed,
                Blocks = blocks
            };

            return job.Schedule(dependency);
        }
    }
}
