using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Сколько воды над ступнями: в столбе под серединой тела, от ступней до первого блока не воды.</summary>
    /// <remarks>
    /// Обобщён по способу чтения блоков, как <see cref="VoxelBox"/>: та же глубина понадобится поиску пути в задании.
    /// Вода заполняет блок целиком, поэтому поверхность — верх верхнего блока воды в столбе.
    /// </remarks>
    public static class WaterDepth
    {
        /// <summary>Ступни, недотянувшие до целой высоты на ошибку float, стоят на ней, а не в блоке под ней.</summary>
        private const float HEIGHT_TOLERANCE = 0.001f;

        /// <summary>Глубже этого вода не считается: для тела любой высоты это уже «с головой».</summary>
        private const int DEEPEST_COUNTED_BLOCKS = 16;

        /// <returns>Метры воды над ступнями; ноль — ступни не в воде.</returns>
        public static float Of<TBlocks>(in TBlocks world, float3 feet)
            where TBlocks : IBlockReader
        {
            int3 feetBlock = new(
                (int)math.floor(feet.x),
                (int)math.floor(feet.y + HEIGHT_TOLERANCE),
                (int)math.floor(feet.z)
            );

            if (world.GetBlock(feetBlock) != BlockType.Water)
                return 0f;

            int surfaceY = feetBlock.y + 1;
            int deepestSurfaceY = feetBlock.y + DEEPEST_COUNTED_BLOCKS;

            while (surfaceY < deepestSurfaceY && world.GetBlock(new int3(feetBlock.x, surfaceY, feetBlock.z)) == BlockType.Water)
                surfaceY++;

            return math.max(surfaceY - feet.y, 0f);
        }
    }
}
