using _Project.Code.Shared.World.Chunks;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>
    /// Заполняет чанк рельефом: на каждую колонну считается высота поверхности,
    /// по ней раскладываются слои блоков и вода, потом из камня вырезаются пещеры.
    /// </summary>
    /// <remarks>
    /// <c>FloatMode.Strict</c> обязателен. Без него компилятор имеет право свернуть
    /// <c>a * b + c</c> в одну FMA-инструкцию с другим округлением, и мир на двух машинах
    /// разойдётся — а ландшафт по сети не едет, каждый генерирует его сам.
    ///
    /// Пещеры вырезаются последним проходом, а не учитываются при раскладке слоёв:
    /// так порядок «сначала форма, потом пустоты» виден прямо в коде, и вода, лежащая
    /// выше поверхности, заведомо не попадает под вырезание.
    /// </remarks>
    [BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.High)]
    public struct TerrainGenerationJob : IJob
    {
        public int3 ChunkCoordinate;
        public int Seed;
        public TerrainParams Terrain;

        [WriteOnly] public NativeArray<byte> Blocks;

        public void Execute()
        {
            int3 origin = ChunkCoordinates.ToWorldOrigin(ChunkCoordinate);
            int padHeight = TerrainShape.TestCoursePadHeight(Seed, Terrain);

            for (int z = 0; z < WorldConstants.CHUNK_SIZE; z++)
            {
                for (int x = 0; x < WorldConstants.CHUNK_SIZE; x++)
                {
                    float2 column = new float2(origin.x + x, origin.z + z);
                    int surfaceHeight = TerrainShape.SurfaceHeight(column, Seed, Terrain);

                    for (int y = 0; y < WorldConstants.CHUNK_SIZE; y++)
                        Blocks[PackedVoxels.IndexOf(x, y, z)] = (byte)BlockAt(origin + new int3(x, y, z), surfaceHeight, padHeight);
                }
            }
        }

        /// <remarks>Карниз, бассейн и поток полигона высотой колонны не задать: это отдельные блоки поверх неё.</remarks>
        private BlockType BlockAt(int3 worldPosition, int surfaceHeight, int padHeight)
        {
            bool isCourseOn = TestCourse.IsOn(Terrain);
            bool isOverhang = isCourseOn && TestCourse.IsOverhangBlock(worldPosition, padHeight);
            bool isPoolFloor = isCourseOn && TestCourse.IsPoolFloor(worldPosition, padHeight);
            bool isGapFloor = isCourseOn && TestCourse.IsJumpGapFloor(worldPosition, padHeight);

            if (isOverhang || isPoolFloor || isGapFloor)
                return BlockType.Stone;

            if (isCourseOn && TestCourse.IsJumpGap(worldPosition, padHeight))
                return BlockType.Air;

            if (isCourseOn && TestCourse.IsPoolWater(worldPosition, padHeight))
                return BlockType.Water;

            BlockType block = TerrainShape.BlockAt(worldPosition.y, surfaceHeight, Terrain);

            if (block == BlockType.Air && isCourseOn && TestCourse.IsUpdraft(worldPosition, padHeight))
                return BlockType.Updraft;

            if (block == BlockType.Air || block == BlockType.Water)
                return block;

            if (TerrainShape.IsCaveAt(worldPosition, surfaceHeight, Seed, Terrain))
                return BlockType.Air;

            return block;
        }
    }
}
