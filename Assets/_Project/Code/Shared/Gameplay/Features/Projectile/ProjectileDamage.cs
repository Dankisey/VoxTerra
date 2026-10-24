using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public sealed class ProjectileDamage
    {
        private const float FULL_SHARE = 1f;

        public float SpeedShareOf(float launchSpeed, float3 velocity)
        {
            return launchSpeed > 0f ? math.length(velocity) / launchSpeed : FULL_SHARE;
        }
    }
}
