using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <summary>Что значит «прервать действие» — одно место на весь бой.</summary>
    /// <remarks>
    /// Прерывание выдают процессор запросов и парирование внутри фичи здоровья, ниже по тику.
    /// Правило одно, иначе парированный рывок остался бы неуязвимым.
    /// </remarks>
    public static class StaggerRules
    {
        public static void Apply(GameEntity target, int durationTicks, uint tick)
        {
            bool isAliveTarget = target != null && target.isEnabled && target.isDead == false;

            if (durationTicks <= 0 || isAliveTarget == false || target.hasCombatActionState == false)
                return;

            uint endsAtTick = tick + (uint)durationTicks;
            uint previousEndsAtTick = target.hasStaggerUntilTick ? target.staggerUntilTick.Value : 0u;
            CombatActionStateComponent action = target.combatActionState;

            target.ReplaceStaggerUntilTick(math.max(previousEndsAtTick, endsAtTick));
            target.ReplaceCombatActionState(
                (ushort)CombatActionId.None,
                (byte)CombatActionPhase.Stagger,
                tick,
                endsAtTick,
                action.ActionStartedAtTick,
                action.ActionInstanceId,
                0,
                action.LockedYaw,
                action.ClaimedTick,
                action.RequestId
            );

            if (target.hasDodgeIFramesUntilTick)
                target.ReplaceDodgeIFramesUntilTick(0u);
        }
    }
}
