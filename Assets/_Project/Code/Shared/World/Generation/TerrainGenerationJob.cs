using _Project.Code.Shared.World.Chunks;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>
    /// Заполняет чанк рельефом: на каждую колонну считается высота поверхности,
    /// по ней раскладываются слои блоков.
    /// </summary>
    /// <remarks>
    /// <c>FloatMode.Strict</c> обязателен. Без него компилятор имеет право свернуть
    /// <c>a * b + c</c> в одну FMA-инструкцию с другим округлением, и мир на двух машинах
    /// разойдётся — а ландшафт по сети не едет, каждый генерирует его сам.
    /// </remarks>
    [BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.High)]
    public struct TerrainGenerationJob : IJob
    {
        public int3 ChunkCoordinate;
        public int Seed;

        [WriteOnly] public NativeArray<byte> Blocks;

        public void Execute()
        {
            int3 origin = ChunkCoordinates.ToWorldOrigin(ChunkCoordinate);

            for (int z = 0; z < WorldConstants.CHUNK_SIZE; z++)
            {
                for (int x = 0; x < WorldConstants.CHUNK_SIZE; x++)
                {
                    float2 column = new float2(origin.x + x, origin.z + z);
                    int surfaceHeight = TerrainShape.SurfaceHeight(column, Seed);

                    for (int y = 0; y < WorldConstants.CHUNK_SIZE; y++)
                    {
                        BlockType block = TerrainShape.BlockAt(origin.y + y, surfaceHeight);
                        Blocks[PackedVoxels.IndexOf(x, y, z)] = (byte)block;
                    }
                }
            }
        }
    }
}
