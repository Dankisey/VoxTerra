using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Общая половина существ: их действия идут по фазам той же машины, что у игрока.</summary>
    /// <remarks>
    /// Стоит между двумя проходами разрешений перед движением: истёкшее прерывание снимается
    /// до ввода и прыжка этого тика. Инструкции действия идут после движения. Решения — когда
    /// бить и куда идти — живут на сервере. Отложенные запросы поведения прошлого тика здесь становятся
    /// обычными: статусы и здоровье ниже по тику их обработают.
    /// </remarks>
    public sealed class MobFeature : Feature
    {
        public MobFeature(SystemsFactory systems) : base(nameof(MobFeature))
        {
            Add(systems.Get<RequestMobStatusesAndHealsSystem>());
            Add(systems.Get<AdvanceMobActionsSystem>());
        }
    }
}
