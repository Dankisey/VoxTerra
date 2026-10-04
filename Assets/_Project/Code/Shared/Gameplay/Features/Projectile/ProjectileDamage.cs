using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Сила попадания снаряда от его скорости — как у стрелы Minecraft.</summary>
    /// <remarks>
    /// Урон растёт и падает со скоростью в момент попадания относительно скорости на вылете: стрела, почти
    /// вставшая в воде, бьёт едва-едва, а падающая с высоты — сильнее. Натяжение лука задаёт и скорость,
    /// и свой множитель урона, поэтому доля считается от собственной скорости вылета, а не от общей для всех.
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
