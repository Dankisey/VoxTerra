using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Общая половина существ: их действия идут по фазам той же машины, что у игрока.</summary>
    /// <remarks>
    /// Стоит после движения и до источников эффектов: инструкции этого тика обязаны видеть уже
    /// сдвинутую фазу, как у игрока, чей шаг двигает фазы раньше всех систем. Решения — когда
    /// бить и куда идти — живут на сервере.
    /// </remarks>
    public sealed class MobFeature : Feature
    {
        public MobFeature(SystemsFactory systems) : base(nameof(MobFeature))
        {
            Add(systems.Get<AdvanceMobActionsSystem>());
        }
    }
}
