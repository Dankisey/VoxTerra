using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public static class FootGroundQuery
    {
        private const int PUSH_OUT_STEPS = 4;
        private const float GROUND_HEIGHT_TOLERANCE = 0.05f;

        public static bool TryFindGround(IWorld world, float3 point, float probeUp, float probeDown, out float groundHeight)
        {
            int column = (int)math.floor(point.x);
            int depth = (int)math.floor(point.z);
            int top = (int)math.floor(point.y + probeUp);
            int bottom = (int)math.floor(point.y - probeDown);

            for (int y = top; y >= bottom; y--)
            {
                if (world.IsSolid(new int3(column, y, depth)) == false)
                    continue;

                groundHeight = y + 1;

                return true;
            }

            groundHeight = point.y;

            return false;
        }

        public static bool TryFindStandableGround(IWorld world, float3 point, float probeUp, float probeDown, out float groundHeight)
        {
            int column = (int)math.floor(point.x);
            int depth = (int)math.floor(point.z);
            int top = (int)math.floor(point.y + probeUp);
            int bottom = (int)math.floor(point.y - probeDown);
            float highestGround = point.y + probeUp + GROUND_HEIGHT_TOLERANCE;
            bool isFreeAbove = world.IsSolid(new int3(column, top + 1, depth)) == false;

            for (int y = top; y >= bottom; y--)
            {
                bool isSolid = world.IsSolid(new int3(column, y, depth));
                bool isSurface = isSolid && isFreeAbove && y + 1 <= highestGround;
                isFreeAbove = isSolid == false;

                if (isSurface == false)
                    continue;

                groundHeight = y + 1;

                return true;
            }

            groundHeight = point.y;

            return false;
        }

        public static float SupportedGroundOf(
            IWorld world,
            float3 root,
            float3 point,
            bool isGrounded,
            CharacterAnimationSettings settings
        )
        {
            LegAnimationSettings legs = settings.Legs;
            bool hasRootGround = isGrounded || TryFindGround(world, root, legs.GroundProbeUp, legs.GroundProbeDown, out _);
            float rootGround = isGrounded ? root.y : GroundOrDefault(world, root, root.y, settings);
            bool hasGround = TryFindGround(world, point, legs.GroundProbeUp, legs.GroundProbeDown, out float ground);

            if (hasRootGround == false)
                return hasGround ? ground : root.y;

            if (hasGround == false)
                return rootGround;

            return math.clamp(ground, rootGround - legs.MaxFootGroundDrop, rootGround + legs.MaxFootRise);
        }

        public static bool HasGroundUnder(IWorld world, float3 root, CharacterAnimationSettings settings)
        {
            return TryFindGround(world, root, settings.Legs.GroundProbeUp, settings.Legs.GroundProbeDown, out float _);
        }

        public static float3 PushedOutOfSolids(IWorld world, float3 point, float3 towardsBody)
        {
            if (IsInsideSolid(world, point) == false)
                return point;

            for (int step = 1; step <= PUSH_OUT_STEPS; step++)
            {
                float3 pulled = math.lerp(point, towardsBody, step / (float)PUSH_OUT_STEPS);

                if (IsInsideSolid(world, pulled) == false)
                    return pulled;
            }

            return towardsBody;
        }

        private static float GroundOrDefault(IWorld world, float3 point, float fallback, CharacterAnimationSettings settings)
        {
            bool hasGround = TryFindGround(world, point, settings.Legs.GroundProbeUp, settings.Legs.GroundProbeDown, out float ground);

            return hasGround ? ground : fallback;
        }

        private static bool IsInsideSolid(IWorld world, float3 point)
        {
            int3 block = new int3((int)math.floor(point.x), (int)math.floor(point.y), (int)math.floor(point.z));

            return world.IsSolid(block);
        }
    }
}
