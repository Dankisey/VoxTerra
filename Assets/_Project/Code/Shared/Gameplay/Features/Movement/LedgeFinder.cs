using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public sealed class LedgeFinder
    {
        private const float HEIGHT_TOLERANCE = 0.001f;

        public bool TryFindAhead(
            IWorld world,
            float3 feet,
            float3 direction,
            float probeDistance,
            float halfWidth,
            float height,
            float maxHeight,
            out float ledgeTop
        )
        {
            ledgeTop = feet.y;

            float3 ahead = feet + direction * probeDistance;
            bool isWallAhead = default(VoxelBox).IsBlocked(world, ahead, halfWidth, height, out _, out _);

            if (isWallAhead == false)
                return false;

            // Treat a float-short ledge face as reached instead of selecting the next block.
            int firstTop = (int)math.ceil(feet.y - HEIGHT_TOLERANCE);

            for (int top = firstTop; top - feet.y <= maxHeight + HEIGHT_TOLERANCE; top++)
            {
                float3 raised = new float3(feet.x, top, feet.z);
                bool isCeilingAbove = default(VoxelBox).IsBlocked(world, raised, halfWidth, height, out _, out _);

                if (isCeilingAbove)
                    return false;

                float3 raisedAhead = new float3(ahead.x, top, ahead.z);
                bool isFreeOnTop = default(VoxelBox).IsBlocked(world, raisedAhead, halfWidth, height, out _, out _) == false;

                if (isFreeOnTop)
                {
                    ledgeTop = top;

                    return true;
                }
            }

            return false;
        }
    }
}
