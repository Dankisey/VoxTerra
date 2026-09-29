using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Stats.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Stats
{
    /// <summary>Модификаторы статов и их пересчёт.</summary>
    /// <remarks>
    /// Стоит после статусов: модификаторы выводятся из их набора, и пересборка обязана идти до
    /// пересчёта. Работают обе системы только после изменения набора; движение читает новые
    /// значения со следующего тика.
    /// </remarks>
    public sealed class StatsFeature : Feature
    {
        public StatsFeature(SystemsFactory systems) : base(nameof(StatsFeature))
        {
            Add(systems.Get<RebuildStatModifiersSystem>());
            Add(systems.Get<ResolveCombatStatsSystem>());
        }
    }
}
