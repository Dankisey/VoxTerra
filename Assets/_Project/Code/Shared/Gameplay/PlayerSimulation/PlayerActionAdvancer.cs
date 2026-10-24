using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    public static class PlayerActionAdvancer
    {
        public static PlayerSimulationState Advance(
            PlayerSimulationState state,
            InputCommand input,
            uint tick,
            PlayerCombatContent combatContent
        )
        {
            bool canRegenerate = tick >= state.Stamina.RegenBlockedUntilTick;

            if (canRegenerate)
                state.Stamina.Current = math.min(combatContent.Dodge.StaminaMax, state.Stamina.Current + combatContent.Dodge.StaminaRegenPerTick);

            state = AbilityRules.Recharge(state, combatContent.Abilities, tick);

            if (CombatActionStateMachine.IsStaggered(state.Combat.Action))
                return WithAction(state, CombatActionStateMachine.AdvanceStagger(state.Combat.Action, tick));

            switch ((CombatActionId)state.Combat.Action.ActionId)
            {
                case CombatActionId.None:
                    return state;

                case CombatActionId.Dodge:
                    return WithAction(state, EndedIfPhaseIsOver(state.Combat.Action, tick));

                default:
                    CombatActionDefinition playingAction = PlayerPlayingAction.Of(state.Combat.Action, combatContent.Katana, combatContent.Bow, combatContent.Abilities);

                    return WithAction(state, AdvanceCombatAction(state.Combat.Action, input, tick, playingAction));
            }
        }

        private static CombatActionState AdvanceCombatAction(CombatActionState action, InputCommand input, uint tick, CombatActionDefinition definition)
        {
            if (ActionCharge.IsCharging(action))
            {
                bool isHeld = PlayerPlayingAction.IsButtonHeld(input, action);

                return CombatActionStateMachine.AdvanceCharge(action, tick, definition, isHeld);
            }

            return CombatActionStateMachine.AdvanceAction(action, tick, definition);
        }

        private static CombatActionState EndedIfPhaseIsOver(CombatActionState action, uint tick)
        {
            return CombatActionStateMachine.IsPhaseOver(action, tick) ? CombatActionStateMachine.Ended(action) : action;
        }

        private static PlayerSimulationState WithAction(PlayerSimulationState state, CombatActionState action)
        {
            state.Combat.Action = action;

            bool hasEnded = action.ActionId == (ushort)CombatActionId.None
                && action.PhaseIndex == (byte)CombatActionPhase.Neutral;

            if (hasEnded)
                state.Combat.ActionTargetNetworkId = AimedTargetRules.NO_TARGET;

            return state;
        }
    }
}
