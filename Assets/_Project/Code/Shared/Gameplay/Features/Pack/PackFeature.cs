using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Pack.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    /// <summary>Память стаи и очередь атаки.</summary>
    /// <remarks>После MobPerceptionFeature, до MobBehaviourFeature: мозг читает свежий сигнал и разрешение.</remarks>
    public sealed class PackFeature : Feature
    {
        public PackFeature(SystemsFactory systems) : base(nameof(PackFeature))
        {
            Add(systems.Get<AssignMobPacksSystem>());
            Add(systems.Get<RegisterPackTargetsSystem>());
            Add(systems.Get<AssignPackAttackPermissionsSystem>());
        }
    }
}
