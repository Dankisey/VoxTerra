using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Авторитетный жизненный цикл выпущенных снарядов.</summary>
    /// <remarks>
    /// <b>Место в тике:</b> источник эффектов, после ближнего боя и до статусов. Потребляет
    /// выстрелы из заряда (лук) и запросы на спавн от способностей, производит запросы урона и статусов —
    /// их разбирают <c>Status</c> и <c>Health</c> ниже по списку.
    ///
    /// Снаряды лука и способностей игрока рождаются в заявленном тике команды и догоняются
    /// по истории тем же шагом полёта, что и живой (<see cref="ProjectileFlight"/>). Обе системы
    /// стоят до движения снарядов, иначе только что созданный снаряд простоял бы на месте лишний тик.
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
