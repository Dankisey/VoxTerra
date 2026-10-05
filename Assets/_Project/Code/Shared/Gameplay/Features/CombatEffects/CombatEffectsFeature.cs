using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <summary>Процессоры мелких эффектов: толчок и прерывание. После источников и до здоровья.</summary>
    /// <remarks>Толчок копится в <c>PendingImpulse</c>; в скорость его кладёт движение следующего тика.</remarks>
    public sealed class CombatEffectsFeature : Feature
    {
        public CombatEffectsFeature(SystemsFactory systems) : base(nameof(CombatEffectsFeature))
        {
            Add(systems.Get<ApplyKnockbackRequestsSystem>());
            Add(systems.Get<ApplyStaggerRequestsSystem>());
            Add(systems.Get<CleanupCombatEffectRequestsSystem>());
        }
    }
}
