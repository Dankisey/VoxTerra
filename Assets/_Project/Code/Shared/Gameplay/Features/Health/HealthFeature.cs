using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Урон, здоровье, смерть и возрождение — авторитетно.</summary>
    /// <remarks>
    /// Порядок — часть правил. Защиты от эффектов применяются первыми, чтобы успеть до фильтров того же тика.
    /// Парирование стоит до неуязвимости, иначе потерялась бы сдача. Вампиризм — сразу после урона.
    /// </remarks>
    public sealed class HealthFeature : Feature
    {
        public HealthFeature(SystemsFactory systems) : base(nameof(HealthFeature))
        {
            Add(systems.Get<ApplyInvulnerabilityRequestsSystem>());
            Add(systems.Get<ApplyInvisibilityRequestsSystem>());
            Add(systems.Get<ApplyParryRequestsSystem>());
            Add(systems.Get<GrantLifestealSystem>());
            Add(systems.Get<ValidateDamageRequestsSystem>());
            Add(systems.Get<FilterDamageByPvPSystem>());
            Add(systems.Get<FilterParriedDamageSystem>());
            Add(systems.Get<FilterInvulnerableDamageSystem>());
            Add(systems.Get<ApplyDamageSystem>());
            Add(systems.Get<ApplyLifestealSystem>());
            Add(systems.Get<ApplyHealSystem>());
            Add(systems.Get<MarkDeadSystem>());
            Add(systems.Get<RegenerateHealthSystem>());
            Add(systems.Get<RespawnDeadSystem>());
            Add(systems.Get<CleanupDamageRequestsSystem>());
            Add(systems.Get<CleanupHealRequestsSystem>());
        }
    }
}
