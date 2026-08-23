using _Project.Code.Shared.World.Chunks;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>
    /// Заполняет чанк плоским миром: ниже поверхности камень, на поверхности трава, выше воздух.
    /// </summary>
    [BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.High)]
    public struct FlatWorldGenerationJob : IJob
    {
        public int3 ChunkCoordinate;
        public int SurfaceHeight;

        [WriteOnly] public NativeArray<byte> Blocks;

        public void Execute()
        {
            int originY = ChunkCoordinates.ToWorldOrigin(ChunkCoordinate).y;

            for (int y = 0; y < WorldConstants.CHUNK_SIZE; y++)
            {
                byte block = (byte)BlockAt(originY + y);

                for (int z = 0; z < WorldConstants.CHUNK_SIZE; z++)
                {
                    for (int x = 0; x < WorldConstants.CHUNK_SIZE; x++)
                        Blocks[PackedVoxels.IndexOf(x, y, z)] = block;
                }
            }
        }

        private BlockType BlockAt(int worldY)
        {
            if (worldY > SurfaceHeight)
                return BlockType.Air;

            if (worldY == SurfaceHeight)
                return BlockType.Grass;

            return BlockType.Stone;
        }
    }
}
