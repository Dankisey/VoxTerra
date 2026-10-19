using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <remarks>
    /// Стоит между двумя проходами разрешений перед движением: истёкшее прерывание снимается
    /// до ввода и прыжка этого тика. Отложенные запросы поведения прошлого тика здесь становятся
    /// обычными: статусы и здоровье ниже по тику их обработают.
    /// </remarks>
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
