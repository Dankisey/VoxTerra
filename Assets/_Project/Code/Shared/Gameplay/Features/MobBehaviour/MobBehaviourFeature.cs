using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour
{
    public sealed class MobBehaviourFeature : Feature
    {
        public MobBehaviourFeature(SystemsFactory systems) : base(nameof(MobBehaviourFeature))
        {
            Add(systems.Get<DecideMobBehaviourSystem>());
            Add(systems.Get<StartRequestedMobAttacksSystem>());
        }
    }
}
