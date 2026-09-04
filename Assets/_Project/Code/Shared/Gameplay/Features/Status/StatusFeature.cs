using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Status
{
    /// <summary>Хранение статусов, их периодические эффекты и снятие.</summary>
    /// <remarks>
    /// <b>Место в тике:</b> после всех источников, которые статусы накладывают, и до статов,
    /// потому что периодический эффект статуса умеет выпускать модификатор. Производит урон
    /// и лечение для <c>Health</c>, стоящей ниже.
    ///
    /// Порядок систем — часть правил. Сначала применяются запросы этого тика, поэтому только
    /// что наложенный статус уже виден. Периодический эффект идёт следом и успевает попасть
    /// в фичи урона того же тика. Истечение и явный dispel считаются последними, иначе статус
    /// на границе своей длительности потерял бы последний тик.
    /// </remarks>
    public sealed class StatusFeature : Feature
    {
        public StatusFeature(SystemsFactory systems) : base(nameof(StatusFeature))
        {
            Add(systems.Get<ApplyStatusRequestsSystem>());
            Add(systems.Get<EmitPeriodicStatusEffectsSystem>());
            Add(systems.Get<ExpireStatusesSystem>());
            Add(systems.Get<DispelStatusesSystem>());
            Add(systems.Get<CleanseStatusesSystem>());
            Add(systems.Get<RemoveStatusesOnDeathSystem>());
            Add(systems.Get<CleanupStatusRequestsSystem>());
        }
    }
}
