using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{

    public sealed class FlatWorldGenerator : IChunkGenerator
    {
        private readonly int _surfaceHeight;

        public FlatWorldGenerator(int surfaceHeight)
        {
            _surfaceHeight = surfaceHeight;
        }

        public JobHandle Schedule(int3 chunkCoordinate, int seed, TerrainParams terrain, NativeArray<byte> blocks, JobHandle dependency)
        {
            FlatWorldGenerationJob job = new FlatWorldGenerationJob
            {
                ChunkCoordinate = chunkCoordinate,
                SurfaceHeight = _surfaceHeight,
                Blocks = blocks
            };

            return job.Schedule(dependency);
        }
    }
}
