using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Продвигает фазу текущего действия игрока после её последнего тика и восстанавливает стамину.</summary>
    public static class PlayerActionAdvancer
    {
        public static PlayerSimulationState Advance(
            PlayerSimulationState state,
            InputCommand input,
            uint tick,
            DodgeDefinition dodge,
            MeleeWeaponDefinition katana,
            BowWeaponDefinition bow,
            AbilitySlots abilities
        )
        {
            bool canRegenerate = tick >= state.StaminaRegenBlockedUntilTick;

            if (canRegenerate)
                state.Stamina = math.min(dodge.StaminaMax, state.Stamina + dodge.StaminaRegenPerTick);

            state = AbilityRules.Recharge(state, abilities, tick);

            if (CombatActionStateMachine.IsStaggered(state.Action))
                return WithAction(state, CombatActionStateMachine.AdvanceStagger(state.Action, tick));

            switch ((CombatActionId)state.Action.ActionId)
            {
                case CombatActionId.None:
                    return state;

                case CombatActionId.Dodge:
                    return WithAction(state, EndedIfPhaseIsOver(state.Action, tick));

                default:
                    CombatActionDefinition playingAction = PlayerPlayingAction.Of(state.Action, katana, bow, abilities);

                    return WithAction(state, AdvanceCombatAction(state.Action, input, tick, playingAction));
            }
        }

        /// <remarks>
        /// Удар, выстрел и способность — одно боевое действие, и фазы у всех двигает общая машина.
        /// Пока действие копит заряд, его ведут правила удержания и отпускания; дальше — фазы definition.
        /// Фиксация удара — его последняя фаза, а не пауза после него: пока она идёт, действие
        /// принадлежит катане, и отсюда же продолжение связки.
        /// </remarks>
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

        /// <remarks>Кончилось действие — вместе с ним уходит и цель способности.</remarks>
        private static PlayerSimulationState WithAction(PlayerSimulationState state, CombatActionState action)
        {
            state.Action = action;

            bool hasEnded = action.ActionId == (ushort)CombatActionId.None
                && action.PhaseIndex == (byte)CombatActionPhase.Neutral;

            if (hasEnded)
                state.ActionTargetNetworkId = AimedTargetRules.NO_TARGET;

            return state;
        }
    }
}
