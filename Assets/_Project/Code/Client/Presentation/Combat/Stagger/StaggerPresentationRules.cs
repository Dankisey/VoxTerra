using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Death;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.PlayerSimulation;

namespace _Project.Code.Client.Presentation.Combat.Stagger
{
    /// <summary>Одна граница показа ошеломления для звёзд и покачивания головы.</summary>
    public static class StaggerPresentationRules
    {
        public static bool IsActiveAt(ICombatantView view, GameEntity combatant, uint tick)
        {
            return IsActiveAt(view, combatant, tick, out _);
        }

        /// <summary>Своя косметика читает предсказанное состояние, чужая — зеркало сервера.</summary>
        public static bool IsActiveAt(ICombatantView view, GameEntity combatant, uint tick, out bool isDead)
        {
            isDead = CombatantDeathRules.IsDead(view, combatant);
            CharacterView character = view as CharacterView;
            PlayerSimulationState state = default(PlayerSimulationState);
            bool hasOwnState = character != null && character.IsOwner && character.TryGetSimulationState(out state);

            if (hasOwnState)
                return IsActiveAt(state.Action, isDead, tick);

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
