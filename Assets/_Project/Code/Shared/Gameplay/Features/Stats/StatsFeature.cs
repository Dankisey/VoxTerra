using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Stats.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Stats
{
    /// <summary>Модификаторы статов и их пересчёт.</summary>
    /// <remarks>
    /// Стоит после всех источников эффектов: однотиковый запрос видит только система ниже источника.
    /// Пересчёт идёт только после изменения набора; движение читает новые значения со следующего тика.
    /// </remarks>
    public sealed class StatsFeature : Feature
    {
        public StatsFeature(SystemsFactory systems) : base(nameof(StatsFeature))
        {
            Add(systems.Get<ApplyStatModifierRequestsSystem>());
            Add(systems.Get<CleanseStatModifiersSystem>());
            Add(systems.Get<ExpireStatModifiersSystem>());
            Add(systems.Get<RemoveStatModifiersOnDeathSystem>());
            Add(systems.Get<ResolveCombatStatsSystem>());
            Add(systems.Get<CleanupStatModifierRequestsSystem>());
        }
    }
}
