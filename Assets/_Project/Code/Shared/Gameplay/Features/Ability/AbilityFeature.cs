using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Pipeline применения способности: запрос, проверка, цели, эффекты.</summary>
    /// <remarks>
    /// <b>Место в тике:</b> первый из источников эффектов, после движения. Потребляет
    /// начавшееся действие владельца, производит запросы урона, лечения, статусов,
    /// модификаторов и толчка — их разбирают <c>Status</c>, <c>Stats</c>,
    /// <c>CombatEffects</c> и <c>Health</c>, стоящие ниже.
    ///
    /// Порядок систем — часть правил. Запрос заводится по уже начавшемуся действию владельца,
    /// затем проверяется, затем получает цели и только потом превращается в эффекты. Разрыв
    /// на четыре шага нужен ровно затем, чтобы новая способность собиралась данными:
    /// targeting и эффекты подставляются из definition, а код остаётся один и тот же.
    /// </remarks>
    public sealed class AbilityFeature : Feature
    {
        public AbilityFeature(SystemsFactory systems) : base(nameof(AbilityFeature))
        {
            Add(systems.Get<CreateAbilityUsageRequestsSystem>());
            Add(systems.Get<ValidateAbilityUsageSystem>());
            Add(systems.Get<ResolveAbilityTargetsSystem>());
            Add(systems.Get<EmitAbilityEffectsSystem>());
            Add(systems.Get<CleanupAbilityUsageRequestsSystem>());
        }
    }
}
