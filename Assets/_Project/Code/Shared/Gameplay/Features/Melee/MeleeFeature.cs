using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Melee.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Melee
{
    /// <summary>Авторитетное создание урона из активных объёмов ближнего боя.</summary>
    /// <remarks>
    /// <b>Место в тике:</b> источник эффектов, после движения — объёмы попадания считаются
    /// по уже перемещённым телам. Производит запросы урона; разбирает их <c>Health</c>,
    /// стоящая ниже в том же тике, и она же прогоняет их через общие фильтры.
    ///
    /// Здесь же ведётся история поз для лаг-компенсации: записать её обязано до того, как
    /// кто-нибудь спросит про прошлый тик.
    ///
    /// Сначала создаются request-entity для новых попаданий, затем устаревшие записи удара
    /// уходят.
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
