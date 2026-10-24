using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public static class ProjectileLaunchPoint
    {
        private const float CHEST_HEIGHT_SHARE = 0.65f;
        private const float MIN_OFFSET_LENGTH = 0.0001f;

        private static readonly float3 _forward = new float3(0f, 0f, 1f);
        private static readonly float3 _right = new float3(1f, 0f, 0f);

        public static float3 AtChestOf(float3 feet, float bodyHeight)
        {
            return feet + new float3(0f, bodyHeight * CHEST_HEIGHT_SHARE, 0f);
        }

        public static float3 Of(IWorld world, ProjectileDefinition projectile, float3 feet, float bodyHeight, float3 aimForward)
        {
            float3 chest = AtChestOf(feet, bodyHeight);
            float3 offset = OffsetOf(projectile, bodyHeight, aimForward);
            float length = math.length(offset);
            bool hasNoOffset = length <= MIN_OFFSET_LENGTH;

            if (hasNoOffset)
                return chest;

            bool isBehindABlock = VoxelRaycast.TryFirstSolid(world, chest, offset, length, out _);

            return isBehindABlock ? chest : chest + offset;
        }

        private static float3 OffsetOf(ProjectileDefinition projectile, float bodyHeight, float3 aimForward)
        {
            float3 local = projectile.LaunchOffset * CharacterRigConstants.ScaleFor(bodyHeight);
            float3 forward = math.normalizesafe(aimForward, _forward);
            float3 right = math.normalizesafe(math.cross(math.up(), forward), _right);
            float3 up = math.cross(forward, right);

            return right * local.x + up * local.y + forward * local.z;
        }
    }
}
