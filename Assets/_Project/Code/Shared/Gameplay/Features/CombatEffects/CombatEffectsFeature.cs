using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <remarks>После источников эффектов и до здоровья.</remarks>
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
