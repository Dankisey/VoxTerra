using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <summary>Процессоры мелких эффектов: толчок, прерывание, импульс. После источников и до здоровья.</summary>
    public sealed class CombatEffectsFeature : Feature
    {
        public CombatEffectsFeature(SystemsFactory systems) : base(nameof(CombatEffectsFeature))
        {
            Add(systems.Get<ApplyKnockbackRequestsSystem>());
            Add(systems.Get<ApplyStaggerRequestsSystem>());
            Add(systems.Get<ApplyPendingImpulsesSystem>());
            Add(systems.Get<CleanupCombatEffectRequestsSystem>());
        }
    }
}
