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
                        Blocks[default(PackedVoxels).IndexOf(x, y, z)] = (byte)BlockAt(origin + new int3(x, y, z), surfaceHeight, padHeight);
                }
            }
        }

        private BlockType BlockAt(int3 worldPosition, int surfaceHeight, int padHeight)
        {
            bool isCourseOn = default(TestCourse).IsOn(Terrain);
            bool isOverhang = isCourseOn && default(TestCourse).IsOverhangBlock(worldPosition, padHeight);
            bool isPoolFloor = isCourseOn && default(TestCourse).IsPoolFloor(worldPosition, padHeight);
            bool isGapFloor = isCourseOn && default(TestCourse).IsJumpGapFloor(worldPosition, padHeight);

            if (isOverhang || isPoolFloor || isGapFloor)
                return BlockType.Stone;

            if (isCourseOn && default(TestCourse).IsJumpGap(worldPosition, padHeight))
                return BlockType.Air;

            if (isCourseOn && default(TestCourse).IsPoolWater(worldPosition, padHeight))
                return BlockType.Water;

            BlockType block = default(TerrainShape).BlockAt(worldPosition.y, surfaceHeight, Terrain);

            if (block == BlockType.Air && isCourseOn && default(TestCourse).IsUpdraft(worldPosition, padHeight))
                return BlockType.Updraft;

            if (block == BlockType.Air || block == BlockType.Water)
                return block;

            if (default(TerrainShape).IsCaveAt(worldPosition, surfaceHeight, Seed, Terrain))
                return BlockType.Air;

            return block;
        }
    }
}
