using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour
{
    public sealed class MobPerceptionFeature : Feature
    {
        public MobPerceptionFeature(SystemsFactory systems) : base(nameof(MobPerceptionFeature))
        {
            Add(systems.Get<NoticeMobAttackersSystem>());
            Add(systems.Get<SenseMobTargetsSystem>());
            Add(systems.Get<CheckMobShotLinesSystem>());
        }
    }
}
