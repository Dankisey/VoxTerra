using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>
    /// Отладочный генератор: ровная площадка из камня с травяным верхом на заданной высоте.
    /// </summary>
    /// <remarks>
    /// Нужен ровно для двух вещей. Во-первых, на нём остаются осмысленными edit-mode тесты
    /// движения: им нужен предсказуемый пол, а не холмы. Во-вторых, он даёт мир без шума
    /// рельефа, в котором сразу видно, что сломалось — движение или генерация.
    ///
    /// Ни сид, ни параметры рельефа он не использует вовсе: площадка одна и та же всегда.
    /// </remarks>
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
