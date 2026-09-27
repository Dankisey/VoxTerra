using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Status
{
    /// <summary>Хранение статусов, их периодические эффекты и снятие.</summary>
    /// <remarks>
    /// Стоит после источников статусов и до статов: периодический эффект умеет выпускать модификатор.
    /// Порядок — часть правил: только что наложенный статус уже виден, периодический эффект успевает
    /// в урон того же тика, а снятие идёт последним, чтобы статус не потерял свой последний тик.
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
