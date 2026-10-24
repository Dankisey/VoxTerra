using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    public sealed class HealthFeature : Feature
    {
        public HealthFeature(SystemsFactory systems) : base(nameof(HealthFeature))
        {
            Add(systems.Get<ValidateDamageRequestsSystem>());
            Add(systems.Get<FilterDamageByPvPSystem>());
            Add(systems.Get<FilterParriedDamageSystem>());
            Add(systems.Get<FilterInvulnerableDamageSystem>());
            Add(systems.Get<ApplyDamageSystem>());
            Add(systems.Get<ApplyLifestealSystem>());
            Add(systems.Get<RequestGliderHitRepliesSystem>());
            Add(systems.Get<ApplyHealSystem>());
            Add(systems.Get<MarkDeadSystem>());
            Add(systems.Get<RegenerateHealthSystem>());
            Add(systems.Get<RespawnDeadSystem>());
            Add(systems.Get<CleanupDamageRequestsSystem>());
            Add(systems.Get<CleanupHealRequestsSystem>());
        }
    }
}
