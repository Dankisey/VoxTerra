using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{

    public readonly struct PathFootprint
    {
        private const float HEIGHT_TOLERANCE = 0.001f;
        private const float BLOCK_MIDDLE = 0.5f;

        public int BlocksOf(float height)
        {
            return (int)math.floor(height + HEIGHT_TOLERANCE);
        }

        public float3 FeetOf(int3 cell, int width)
        {
            float offset = IsOdd(width) ? BLOCK_MIDDLE : 0f;

            return new float3(cell.x + offset, cell.y, cell.z + offset);
        }

        public int3 CellOf(float3 feet, int width)
        {
            float offset = IsOdd(width) ? 0f : BLOCK_MIDDLE;
            int x = (int)math.floor(feet.x + offset);
            int z = (int)math.floor(feet.z + offset);
            int y = (int)math.floor(feet.y + HEIGHT_TOLERANCE);

            return new int3(x, y, z);
        }

        private bool IsOdd(int width)
        {
            return (width & 1) == 1;
        }
    }
}
