using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    public sealed class AbilityFeature : Feature
    {
        public AbilityFeature(SystemsFactory systems) : base(nameof(AbilityFeature))
        {
            Add(systems.Get<EmitParryRepliesSystem>());
            Add(systems.Get<EmitGliderHitRepliesSystem>());
        }
    }
}
