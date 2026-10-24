using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.MobSteering.Systems;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    public sealed class MobSteeringFeature : Feature
    {
        public MobSteeringFeature(SystemsFactory systems) : base(nameof(MobSteeringFeature))
        {
            Add(systems.Get<SteerMobsAlongPathsSystem>());
        }
    }
}
