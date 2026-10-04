using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Суммы твёрдых блоков и воды по чанку с запасом: число таких блоков в любой коробке — за восемь чтений.</summary>
    /// <remarks>
    /// Кэш проходимости спрашивает коробку тела, опору и воду вокруг для каждой клетки чанка и каждого
    /// телосложения. Прямым чтением тело 6×8 блоков стоило бы сотни чтений на клетку; через суммы цена
    /// не зависит от размера тела. Запас вокруг чанка покрывает самое широкое и самое высокое тело графа,
    /// опору под нижним слоем и кольцо воды вокруг.
    ///
    /// Статический ради задания Burst.
    /// </remarks>
    public static class PathBlockSums
    {
        /// <summary>Запас по горизонтали: половина самого широкого тела, кольцо воды и блок сверху.</summary>
        public const int SIDE_MARGIN = PathGraphLimits.MAX_WIDTH / 2 + 2;

        /// <summary>Запас вниз: слой опоры под нижним слоем чанка.</summary>
        public const int BOTTOM_MARGIN = 1;

        public const int SIZE_X = WorldConstants.CHUNK_SIZE + 2 * SIDE_MARGIN;
        public const int SIZE_Y = WorldConstants.CHUNK_SIZE + BOTTOM_MARGIN + PathGraphLimits.MAX_HEIGHT;
        public const int SIZE_Z = SIZE_X;

        /// <summary>Длина массива сумм: на единицу больше по каждой оси.</summary>
        public const int VOLUME = (SIZE_X + 1) * (SIZE_Y + 1) * (SIZE_Z + 1);

        public static int3 OriginOf(int3 chunk)
        {
            return ChunkCoordinates.ToWorldOrigin(chunk) - new int3(SIDE_MARGIN, BOTTOM_MARGIN, SIDE_MARGIN);
        }

        /// <summary>Заполняет суммы твёрдых блоков и воды для чанка.</summary>
        public static void Fill(ChunkBlockReader blocks, int3 chunk, NativeArray<int> solidSums, NativeArray<int> waterSums)
        {
            int3 origin = OriginOf(chunk);

            for (int y = 0; y <= SIZE_Y; y++)
            {
                for (int z = 0; z <= SIZE_Z; z++)
                {
                    for (int x = 0; x <= SIZE_X; x++)
                    {
                        int index = IndexOf(x, y, z);
                        bool isEdge = x == 0 || y == 0 || z == 0;

                        if (isEdge)
                        {
                            solidSums[index] = 0;
                            waterSums[index] = 0;

                            continue;
                        }

                        int3 block = origin + new int3(x - 1, y - 1, z - 1);
                        int isSolid = blocks.IsSolid(block) ? 1 : 0;
                        int isWater = blocks.GetBlock(block) == BlockType.Water ? 1 : 0;
                        solidSums[index] = isSolid + Accumulated(solidSums, x, y, z);
                        waterSums[index] = isWater + Accumulated(waterSums, x, y, z);
                    }
                }
            }
        }

        /// <summary>Сколько отмеченных блоков в коробке от <paramref name="min"/> до <paramref name="max"/> включительно, в мировых координатах.</summary>
        public static int CountIn(NativeArray<int> sums, int3 origin, int3 min, int3 max)
        {
            int3 low = min - origin;
            int3 high = max - origin + 1;

            return sums[IndexOf(high.x, high.y, high.z)]
                - sums[IndexOf(low.x, high.y, high.z)]
                - sums[IndexOf(high.x, low.y, high.z)]
                - sums[IndexOf(high.x, high.y, low.z)]
                + sums[IndexOf(low.x, low.y, high.z)]
                + sums[IndexOf(low.x, high.y, low.z)]
                + sums[IndexOf(high.x, low.y, low.z)]
                - sums[IndexOf(low.x, low.y, low.z)];
        }

        private static int Accumulated(NativeArray<int> sums, int x, int y, int z)
        {
            return sums[IndexOf(x - 1, y, z)]
                + sums[IndexOf(x, y - 1, z)]
                + sums[IndexOf(x, y, z - 1)]
                - sums[IndexOf(x - 1, y - 1, z)]
                - sums[IndexOf(x - 1, y, z - 1)]
                - sums[IndexOf(x, y - 1, z - 1)]
                + sums[IndexOf(x - 1, y - 1, z - 1)];
        }

        private static int IndexOf(int x, int y, int z)
        {
            return (y * (SIZE_Z + 1) + z) * (SIZE_X + 1) + x;
        }
    }
}
