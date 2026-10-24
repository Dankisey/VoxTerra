using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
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
