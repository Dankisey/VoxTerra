using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public static class WindupTracking
    {
        public static bool IsTracking(CombatActionState action, CombatActionDefinition definition, uint tick)
        {
            bool isWindup = action.PhaseIndex == (byte)CombatActionPhase.Windup && action.ActionId != (ushort)CombatActionId.None;

            if (definition == null || definition.TracksTargetInWindup == false || isWindup == false)
                return false;

            return tick + (uint)definition.CourseLockTicks < action.PhaseEndsAtTick;
        }
    }
}
