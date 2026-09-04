using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Stats.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Stats
{
    /// <summary>Модификаторы статов и их пересчёт в resolved-значения.</summary>
    /// <remarks>
    /// Фича стоит после всех источников эффектов: запрос модификатора живёт один тик и
    /// уничтожается в конце — увидеть его успевает только система, стоящая ниже источника.
    /// Пересчёт идёт не каждый тик, а после изменения набора: истечение срока и смерть тоже
    /// помечают набор грязным. Движение читает уже пересчитанные значения со следующего тика.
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
