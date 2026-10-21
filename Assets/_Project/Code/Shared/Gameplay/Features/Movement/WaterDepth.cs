using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public static class WaterDepth
    {
        // Snap float-short feet to the face instead of reading the block below.
        private const float HEIGHT_TOLERANCE = 0.001f;

        private const int DEEPEST_COUNTED_BLOCKS = 16;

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
