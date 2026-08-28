using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <summary>Процессоры атомарных эффектов, у которых нет своей большой механики.</summary>
    /// <remarks>
    /// Фича стоит после источников эффектов (способности, оружие, снаряды, статусы) и до
    /// здоровья: прерывание обязано увидеть действие того же тика, а урон применяется уже
    /// в своей фиче. Импульс копится в компоненте и не пишет скорость предсказываемого игрока.
    /// </remarks>
    public sealed class CombatEffectsFeature : Feature
    {
        public CombatEffectsFeature(SystemsFactory systems) : base(nameof(CombatEffectsFeature))
        {
            Add(systems.Get<ApplyKnockbackRequestsSystem>());
            Add(systems.Get<ApplyStaggerRequestsSystem>());
            Add(systems.Get<ApplyResourceChangeRequestsSystem>());
            Add(systems.Get<ApplyPendingImpulsesSystem>());
            Add(systems.Get<CleanupCombatEffectRequestsSystem>());
        }
    }
}
