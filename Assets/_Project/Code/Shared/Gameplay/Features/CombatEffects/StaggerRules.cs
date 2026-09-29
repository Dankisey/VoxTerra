using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <summary>Что значит «прервать действие» — одно место на весь бой.</summary>
    /// <remarks>
    /// Прерывание выдают процессор запросов и парирование внутри фичи здоровья, ниже по тику.
    /// Правило одно, иначе парированный рывок остался бы неуязвимым. Срок прерывания — конец
    /// фазы <c>Stagger</c> в состоянии действия: оно едет в снимке reconcile, и владелец видит
    /// тот же запрет начать новое действие, что и сервер.
    /// </remarks>
    public static class StaggerRules
    {
        public static void Apply(GameEntity target, int durationTicks, uint tick)
        {
            bool isAliveTarget = target != null && target.isEnabled && target.isDead == false;

            if (durationTicks <= 0 || isAliveTarget == false || target.hasCombatActionState == false)
                return;

            CombatActionState action = target.combatActionState.Value;
            target.ReplaceCombatActionState(CombatActionStateMachine.Staggered(action, tick, durationTicks));

            if (target.hasDodgeIFramesUntilTick)
                target.ReplaceDodgeIFramesUntilTick(0u);
        }
    }
}
