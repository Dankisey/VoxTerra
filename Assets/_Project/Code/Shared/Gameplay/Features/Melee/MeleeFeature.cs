using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Melee.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Melee
{
    /// <summary>Авторитетное создание урона из активных объёмов ближнего боя.</summary>
    /// <remarks>
    /// Сначала создаются request-entity для новых попаданий, затем устаревшие записи удара
    /// уходят. HealthFeature стоит следующей, поэтому в том же тике пропускает запрос через
    /// все общие фильтры урона.
    /// </remarks>
    public sealed class MeleeFeature : Feature
    {
        public MeleeFeature(SystemsFactory systems) : base(nameof(MeleeFeature))
        {
            Add(systems.Get<RecordCombatHistorySystem>());
            Add(systems.Get<CreateKatanaDamageRequestsSystem>());
            Add(systems.Get<DestroyExpiredMeleeHitRecordsSystem>());
        }
    }
}
