using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Откуда вылетает снаряд относительно тела того, кто его выпустил.</summary>
    public static class ProjectileLaunchPoint
    {
        private const float CHEST_HEIGHT_SHARE = 0.65f;

        public static float3 AtChestOf(float3 feet, float bodyHeight)
        {
            return feet + new float3(0f, bodyHeight * CHEST_HEIGHT_SHARE, 0f);
        }
    }
}
