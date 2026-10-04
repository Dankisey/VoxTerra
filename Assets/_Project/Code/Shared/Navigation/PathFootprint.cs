using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Переводит клетку пути в ступни тела и обратно.</summary>
    /// <remarks>
    /// Клетка — блок, на уровне которого стоят ступни. Тело нечётной ширины стоит в середине блока,
    /// чётной — на углу между блоками: иначе тело шириной в два блока задевало бы три.
    /// </remarks>
    public static class PathFootprint
    {
        private const float HEIGHT_TOLERANCE = 0.001f;
        private const float BLOCK_MIDDLE = 0.5f;

        public static float3 FeetOf(int3 cell, int width)
        {
            float offset = IsOdd(width) ? BLOCK_MIDDLE : 0f;

            return new float3(cell.x + offset, cell.y, cell.z + offset);
        }

        /// <remarks>Ступни, недотянувшие до целой высоты на ошибку float, стоят на ней.</remarks>
        public static int3 CellOf(float3 feet, int width)
        {
            float offset = IsOdd(width) ? 0f : BLOCK_MIDDLE;
            int x = (int)math.floor(feet.x + offset);
            int z = (int)math.floor(feet.z + offset);
            int y = (int)math.floor(feet.y + HEIGHT_TOLERANCE);

            return new int3(x, y, z);
        }

        private static bool IsOdd(int width)
        {
            return (width & 1) == 1;
        }
    }
}
