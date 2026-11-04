using _Project.Code.Shared.World.Chunks;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{

    [BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.High)]
    public struct TerrainGenerationJob : IJob
    {
        public int3 ChunkCoordinate;
        public int Seed;
        public TerrainParams Terrain;

        [WriteOnly] public NativeArray<byte> Blocks;

        public void Execute()
        {
            int3 origin = default(ChunkCoordinates).ToWorldOrigin(ChunkCoordinate);
            int padHeight = default(TerrainShape).TestCoursePadHeight(Seed, Terrain);

            for (int z = 0; z < WorldConstants.CHUNK_SIZE; z++)
            {
                for (int x = 0; x < WorldConstants.CHUNK_SIZE; x++)
                {
                    float2 column = new float2(origin.x + x, origin.z + z);
                    int surfaceHeight = default(TerrainShape).SurfaceHeight(column, Seed, Terrain);

                    for (int y = 0; y < WorldConstants.CHUNK_SIZE; y++)
                    {
                        int3 worldPosition = origin + new int3(x, y, z);
                        BlockType block = default(TerrainBlockPicker).BlockAt(worldPosition, surfaceHeight, padHeight, Seed, Terrain);
                        Blocks[default(PackedVoxels).IndexOf(x, y, z)] = (byte)block;
                    }
                }
            }
        }
    }
}
