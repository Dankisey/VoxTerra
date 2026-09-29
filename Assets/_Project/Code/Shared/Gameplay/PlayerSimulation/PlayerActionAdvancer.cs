using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Projectile;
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
                case CombatActionId.Katana:
                    return WithAction(state, AdvanceKatana(state.Action, tick, katana));

                case CombatActionId.Bow:
                    return AdvanceBow(state, input, tick, bow);

                case CombatActionId.Ability:
                    return WithAction(state, AdvanceAbility(state.Action, tick, abilities));

                case CombatActionId.None:
                    return state;

                default:
                    return WithAction(state, EndedIfPhaseIsOver(state.Action, tick));
            }
        }

        /// <remarks>
        /// Фиксация — последняя фаза удара, а не пауза после него: пока она идёт, действие
        /// принадлежит катане, и отсюда же продолжение связки.
        /// </remarks>
        private static CombatActionState AdvanceKatana(CombatActionState action, uint tick, MeleeWeaponDefinition katana)
        {
            bool hasStrike = katana != null && action.ComboIndex < katana.Actions.Count;

            if (hasStrike == false)
                return CombatActionStateMachine.Ended(action);

            CombatActionTiming strike = katana.Actions[action.ComboIndex];
            bool isRecoveryOver = action.PhaseIndex == (byte)CombatActionPhase.Recovery
                && CombatActionStateMachine.IsPhaseOver(action, tick);

            if (isRecoveryOver)
                return CombatActionStateMachine.WithPhase(action, CombatActionPhase.Finish, tick + 1u, strike.FinishTicks);

            return CombatActionStateMachine.AdvanceStrike(action, tick, strike.ActiveTicks, strike.RecoveryTicks);
        }

        private static CombatActionState AdvanceAbility(CombatActionState action, uint tick, AbilitySlots abilities)
        {
            AbilityDefinition definition = abilities.At(action.ComboIndex);

            if (definition == null)
                return CombatActionStateMachine.Ended(action);

            return CombatActionStateMachine.AdvanceStrike(action, tick, definition.ActiveTicks, definition.RecoveryTicks);
        }

        /// <remarks>Удержание натягивает лук до предела; отпускание либо отменяет выстрел, либо выпускает стрелу.</remarks>
        private static PlayerSimulationState AdvanceBow(PlayerSimulationState state, InputCommand input, uint tick, BowWeaponDefinition bow)
        {
            if (bow == null)
                return WithAction(state, CombatActionStateMachine.Ended(state.Action));

            if (PlayerCombatActions.IsDrawingBow(state))
                return WithAction(state, AdvanceBowDraw(state.Action, input, tick, bow));

            if (state.Action.PhaseIndex == (byte)CombatActionPhase.Release)
                return WithAction(state, AdvanceBowRelease(state.Action, tick, bow));

            return WithAction(state, EndedIfPhaseIsOver(state.Action, tick));
        }

        private static CombatActionState AdvanceBowDraw(CombatActionState action, InputCommand input, uint tick, BowWeaponDefinition bow)
        {
            bool isAttackHeld = (input.HeldButtons & PlayerInputButtons.PrimaryAttack) != PlayerInputButtons.None;

            if (isAttackHeld == false)
            {
                if (BowDraw.IsReleasedEarly(bow, action.ActionStartedAtTick, tick))
                    return CombatActionStateMachine.Ended(action);

                return CombatActionStateMachine.WithPhase(action, CombatActionPhase.Release, tick, bow.ReleaseTicks);
            }

            bool isFullyDrawn = BowDraw.DrawTicks(bow, action.ActionStartedAtTick, tick) >= (uint)bow.MaxDrawTicks;

            if (isFullyDrawn)
                action.PhaseIndex = (byte)CombatActionPhase.Hold;

            return action;
        }

        private static CombatActionState AdvanceBowRelease(CombatActionState action, uint tick, BowWeaponDefinition bow)
        {
            if (CombatActionStateMachine.IsPhaseOver(action, tick) == false)
                return action;

            return CombatActionStateMachine.WithPhase(action, CombatActionPhase.Recovery, tick + 1u, bow.RecoveryTicks);
        }

        private static CombatActionState EndedIfPhaseIsOver(CombatActionState action, uint tick)
        {
            return CombatActionStateMachine.IsPhaseOver(action, tick) ? CombatActionStateMachine.Ended(action) : action;
        }

        /// <remarks>Кончилось действие — вместе с ним уходят и цель способности, и кадры рывка.</remarks>
        private static PlayerSimulationState WithAction(PlayerSimulationState state, CombatActionState action)
        {
            state.Action = action;

            bool hasEnded = action.ActionId == (ushort)CombatActionId.None
                && action.PhaseIndex == (byte)CombatActionPhase.Neutral;

            if (hasEnded)
            {
                state.ActionTargetNetworkId = AimedTargetRules.NO_TARGET;
                state.DodgeIFramesUntilTick = 0u;
            }

            return state;
        }
    }
}
