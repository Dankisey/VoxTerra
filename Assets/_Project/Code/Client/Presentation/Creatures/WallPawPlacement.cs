using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Creatures
{
    public static class WallPawPlacement
    {
        public const float WALL_PITCH = -math.PI * 0.5f;

        // Probe above the floor boundary so rounding cannot classify a planted paw as embedded.
        private const float FLOOR_TOLERANCE = 0.02f;

        private const float BACK_OFF_STEP = 0.05f;

        private const float PAW_HALF_THICKNESS = 0.06f;

        private const float RAISED_HEIGHT = 0.25f;

        public static bool TryMoveOutOfWall(IWorld world, float3 foot, float3 bodyRoot, out float3 placed, out bool isLeaning)
        {
            placed = foot;
            isLeaning = false;
            float3 probe = foot + new float3(0f, FLOOR_TOLERANCE, 0f);

            if (IsSolidAt(world, probe) == false)
                return false;

            float3 towardsBody = new float3(bodyRoot.x - foot.x, 0f, bodyRoot.z - foot.z);
            float distanceToBody = math.length(towardsBody);

            if (distanceToBody <= BACK_OFF_STEP)
                return false;

            float3 direction = towardsBody / distanceToBody;

            for (float distance = BACK_OFF_STEP; distance <= distanceToBody; distance += BACK_OFF_STEP)
            {
                if (IsSolidAt(world, probe + direction * distance))
                    continue;

                placed = foot + direction * math.min(distance + PAW_HALF_THICKNESS, distanceToBody);
                isLeaning = foot.y - bodyRoot.y > RAISED_HEIGHT;

                return true;
            }

            return false;
        }

        private static bool IsSolidAt(IWorld world, float3 point)
        {
            return world.IsSolid((int3)math.floor(point));
        }
    }
}
