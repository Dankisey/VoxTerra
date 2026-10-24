using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    public sealed class PlayerActionAdvancer
    {
        private readonly AbilityRules _abilityRules;
        private readonly ActionCharge _actionCharge;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly PlayerPlayingAction _playerPlayingAction;

        public PlayerActionAdvancer(
            AbilityRules abilityRulesDependency,
            ActionCharge actionChargeDependency,
            CharacterCapabilityRules characterCapabilityRulesDependency,
            CombatActionStateMachine combatActionStateMachineDependency,
            PlayerPlayingAction playerPlayingActionDependency
        )
        {
            _abilityRules = abilityRulesDependency;
            _actionCharge = actionChargeDependency;
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _combatActionStateMachine = combatActionStateMachineDependency;
            _playerPlayingAction = playerPlayingActionDependency;
        }

        public PlayerSimulationState Advance(
            PlayerSimulationState state,
            InputCommand input,
            uint tick,
            PlayerCombatContent combatContent
        )
        {
            bool canRegenerate = tick >= state.Stamina.RegenBlockedUntilTick;

            if (canRegenerate)
                state.Stamina.Current = math.min(combatContent.Dodge.StaminaMax, state.Stamina.Current + combatContent.Dodge.StaminaRegenPerTick);

            state = _abilityRules.Recharge(state, combatContent.Abilities, tick);

            if (_characterCapabilityRules.IsStaggered(state.Combat.Action))
                return WithAction(state, _combatActionStateMachine.AdvanceStagger(state.Combat.Action, tick));

            switch ((CombatActionId)state.Combat.Action.ActionId)
            {
                case CombatActionId.None:
                    return state;

                case CombatActionId.Dodge:
                    return WithAction(state, EndedIfPhaseIsOver(state.Combat.Action, tick));

                default:
                    CombatActionDefinition playingAction = _playerPlayingAction.Of(state.Combat.Action, combatContent.Katana, combatContent.Bow, combatContent.Abilities);

                    return WithAction(state, AdvanceCombatAction(state.Combat.Action, input, tick, playingAction));
            }
        }

        private CombatActionState AdvanceCombatAction(CombatActionState action, InputCommand input, uint tick, CombatActionDefinition definition)
        {
            if (_actionCharge.IsCharging(action))
            {
                bool isHeld = _playerPlayingAction.IsButtonHeld(input, action);

                return _combatActionStateMachine.AdvanceCharge(action, tick, definition, isHeld);
            }

            return _combatActionStateMachine.AdvanceAction(action, tick, definition);
        }

        private CombatActionState EndedIfPhaseIsOver(CombatActionState action, uint tick)
        {
            return _combatActionStateMachine.IsPhaseOver(action, tick) ? _combatActionStateMachine.Ended(action) : action;
        }

        private PlayerSimulationState WithAction(PlayerSimulationState state, CombatActionState action)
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
