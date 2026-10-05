using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.MobSteering.Systems;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    /// <summary>Рулёжка существ: ведёт их по найденным путям к точкам, выбранным поведением.</summary>
    /// <remarks>
    /// Стоит после поиска путей: путь, найденный в этом тике, ведёт существо сразу. Направление и запрос
    /// прыжка движение прочтёт в начале следующего тика; запрос пути, оставленный здесь, найдётся следующим тиком.
    /// </remarks>
    public sealed class MobSteeringFeature : Feature
    {
        public MobSteeringFeature(SystemsFactory systems) : base(nameof(MobSteeringFeature))
        {
            Add(systems.Get<SteerMobsAlongPathsSystem>());
        }
    }
}
