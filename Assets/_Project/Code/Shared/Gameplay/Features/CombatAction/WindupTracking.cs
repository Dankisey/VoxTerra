using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Следит ли замах существа за целью сейчас: доворот разрешён до фиксации курса.</summary>
    /// <remarks>Статический: один ответ нужен владельцу разрешений и владельцу фаз моба.</remarks>
    public static class WindupTracking
    {
        public static bool IsTracking(CombatActionState action, CombatActionDefinition definition, uint tick)
        {
            bool isWindup = action.PhaseIndex == (byte)CombatActionPhase.Windup && action.ActionId != (ushort)CombatActionId.None;

            if (definition == null || definition.TracksTargetInWindup == false || isWindup == false)
                return false;

            // Конец замаха — начало активной фазы; курс замирает за CourseLockTicks до него.
            return tick + (uint)definition.CourseLockTicks < action.PhaseEndsAtTick;
        }
    }
}
