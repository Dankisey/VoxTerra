using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <remarks>
    /// Источник эффектов после ближнего боя и до статусов: запросы урона и статусов разбирают <c>Status</c>
    /// и <c>Health</c> ниже. Спавн стоит до движения снарядов, иначе созданный снаряд простоял бы лишний тик.
    /// </remarks>
    public sealed class ProjectileFeature : Feature
    {
        public ProjectileFeature(SystemsFactory systems) : base(nameof(ProjectileFeature))
        {
            Add(systems.Get<LaunchChargedShotsSystem>());
            Add(systems.Get<SpawnRequestedProjectilesSystem>());
            Add(systems.Get<AdvanceProjectilesSystem>());
            Add(systems.Get<CleanupProjectileSpawnRequestsSystem>());
        }
    }
}
