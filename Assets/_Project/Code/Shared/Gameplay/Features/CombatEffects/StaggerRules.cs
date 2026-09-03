using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <summary>Что значит «прервать действие»: одно место на весь бой.</summary>
    /// <remarks>
    /// Правило вынесено из системы-процессора потому, что прерывание выдаётся из двух мест
    /// и в разных концах тика. Обычный запрос приходит от источников эффектов, стоящих выше,
    /// и его разбирает процессор фичи эффектов. А парирование выдаёт сдачу уже <b>внутри</b>
    /// фичи здоровья, ниже по тику: запрос от неё процессор не увидит вовсе, а cleanup
    /// в конце кадра его снесёт.
    ///
    /// Скопировать три строки во второе место было нельзя: прерывание не сводится к сроку —
    /// оно ещё и сбрасывает текущее действие в фазу прерывания и гасит кадры неуязвимости
    /// рывка. Разойдись эти два места, и парированный рывок остался бы неуязвимым.
    /// </remarks>
    public static class StaggerRules
    {
        public static void Apply(GameEntity target, int durationTicks, uint tick)
        {
            if (durationTicks <= 0 || target == null || target.isEnabled == false)
                return;

            if (target.isDead || target.hasCombatActionState == false)
                return;

            uint endsAtTick = tick + (uint)durationTicks;
            uint previousEndsAtTick = target.hasStaggerUntilTick ? target.staggerUntilTick.Value : 0u;

            target.ReplaceStaggerUntilTick(math.max(previousEndsAtTick, endsAtTick));
            target.ReplaceCombatActionState(
                (ushort)CombatActionId.None,
                (byte)CombatActionPhase.Stagger,
                tick,
                endsAtTick,
                target.combatActionState.ActionStartedAtTick,
                target.combatActionState.ActionInstanceId,
                0,
                target.combatActionState.LockedYaw,
                target.combatActionState.ClaimedTick,
                target.combatActionState.RequestId);

            if (target.hasDodgeIFramesUntilTick)
                target.ReplaceDodgeIFramesUntilTick(0u);
        }
    }
}
