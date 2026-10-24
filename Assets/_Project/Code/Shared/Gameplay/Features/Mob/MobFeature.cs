using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    public sealed class MobFeature : Feature
    {
        public MobFeature(SystemsFactory systems) : base(nameof(MobFeature))
        {
            Add(systems.Get<RequestMobStatusesAndHealsSystem>());
            Add(systems.Get<AdvanceMobActionsSystem>());
            Add(systems.Get<LaunchMobLeapsSystem>());
            Add(systems.Get<StaggerMobsRunningIntoWallsSystem>());
        }
    }
}
