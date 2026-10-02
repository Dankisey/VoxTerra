using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <summary>Что значит «прервать действие» — одно место на весь бой.</summary>
    /// <remarks>
    /// Срок прерывания — конец фазы <c>Stagger</c> в состоянии действия: оно едет в снимке
    /// reconcile, и владелец видит тот же запрет начать новое действие, что и сервер.
    /// Неуязвимость здесь не трогается: прервать неуязвимого нельзя вовсе — чужое прерывание
    /// на него не ложится ещё в <c>CombatEffectEmitter</c>.
    /// </remarks>
    public static class StaggerRules
    {
        public static void Apply(GameEntity target, int durationTicks, uint tick)
        {
            bool isAliveTarget = LivingEntityFinder.IsLiving(target);

            if (durationTicks <= 0 || isAliveTarget == false || target.hasCombatActionState == false)
                return;

            CombatActionState action = target.combatActionState.Value;
            target.ReplaceCombatActionState(CombatActionStateMachine.Staggered(action, tick, durationTicks));
        }
    }
}
