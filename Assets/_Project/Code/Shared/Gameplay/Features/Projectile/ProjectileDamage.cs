using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <remarks>
    /// Натяжение лука задаёт и скорость, и свой множитель урона, поэтому доля считается от собственной
    /// скорости вылета, а не от общей для всех.
    /// </remarks>
    public static class ProjectileDamage
    {
        private const float FULL_SHARE = 1f;

        /// <param name="launchSpeed">Скорость на вылете; ноль — снаряд без скорости, доля полная.</param>
        public static float SpeedShareOf(float launchSpeed, float3 velocity)
        {
            return launchSpeed > 0f ? math.length(velocity) / launchSpeed : FULL_SHARE;
        }
    }
}
