using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Status
{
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
