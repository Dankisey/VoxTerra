using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Авторитетный жизненный цикл выпущенных снарядов.</summary>
    /// <remarks>
    /// Снаряд лука откатывается к тику выпуска и догоняется по истории, снаряд способности
    /// стартует из текущего тика. Обе системы стоят до движения снарядов, иначе только что
    /// созданная стрела простояла бы на месте лишний тик.
    /// </remarks>
    public sealed class ProjectileFeature : Feature
    {
        public ProjectileFeature(SystemsFactory systems) : base(nameof(ProjectileFeature))
        {
            Add(systems.Get<SpawnReleasedBowProjectilesSystem>());
            Add(systems.Get<SpawnRequestedProjectilesSystem>());
            Add(systems.Get<AdvanceProjectilesSystem>());
            Add(systems.Get<CleanupProjectileSpawnRequestsSystem>());
        }
    }
}
