using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Death;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Client.Presentation.Combat.Stagger
{
    public static class StaggerPresentationRules
    {
        public static bool IsActiveAt(GameEntity combatant, uint tick, out bool isDead)
        {
            isDead = CombatantDeathRules.IsDead(combatant);

            return IsActiveAt(combatant, tick);
        }

        public static bool IsActiveAt(GameEntity combatant, uint tick)
        {
            bool hasAction = combatant != null && combatant.isEnabled && combatant.hasCombatActionState;

            return hasAction && IsActiveAt(combatant.combatActionState.Value, combatant.isDead, tick);
        }

        public static bool IsActiveAt(CombatActionState action, bool isDead, uint tick)
        {
            bool isInPhase = tick >= action.PhaseStartedAtTick && tick < action.PhaseEndsAtTick;

            return isDead == false && CombatActionStateMachine.IsStaggered(action) && isInPhase;
        }
    }
}
