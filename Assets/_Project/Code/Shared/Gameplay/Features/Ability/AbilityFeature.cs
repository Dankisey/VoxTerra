using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Применение способности: запрос, проверка, цели, эффекты — первый источник эффектов после движения.</summary>
    /// <remarks>
    /// Четыре шага нужны, чтобы новая способность собиралась данными, а код оставался тем же.
    /// Первым идёт отложенный ответ парирования: он тоже эффект способности, только пойманный тиком раньше.
    /// </remarks>
    public sealed class AbilityFeature : Feature
    {
        public AbilityFeature(SystemsFactory systems) : base(nameof(AbilityFeature))
        {
            Add(systems.Get<EmitParryRepliesSystem>());
            Add(systems.Get<CreateAbilityUsageRequestsSystem>());
            Add(systems.Get<ValidateAbilityUsageSystem>());
            Add(systems.Get<ResolveAbilityTargetsSystem>());
            Add(systems.Get<EmitAbilityEffectsSystem>());
            Add(systems.Get<CleanupAbilityUsageRequestsSystem>());
        }
    }
}
