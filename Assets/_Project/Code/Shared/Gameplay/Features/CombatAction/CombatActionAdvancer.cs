using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Продвигает фазу текущего действия после её последнего тика и восстанавливает стамину.</summary>
    public static class CombatActionAdvancer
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

            bool isStaggerOver = state.ActionPhaseIndex == (byte)CombatActionPhase.Stagger && IsPhaseOver(state, tick);

            if (isStaggerOver)
                return ClearAction(state);

            switch ((CombatActionId)state.ActionId)
            {
                case CombatActionId.Katana:
                    return AdvanceKatana(state, tick, katana);

                case CombatActionId.Bow:
                    return AdvanceBow(state, input, tick, bow);

                case CombatActionId.Ability:
                    return AdvanceAbility(state, tick, abilities);

                case CombatActionId.None:
                    return state;

                default:
                    return IsPhaseOver(state, tick) ? ClearAction(state) : state;
            }
        }

        /// <remarks>
        /// Фиксация — последняя фаза удара, а не пауза после него: пока она идёт, действие
        /// принадлежит катане, и отсюда же продолжение связки.
        /// </remarks>
        private static PlayerSimulationState AdvanceKatana(PlayerSimulationState state, uint tick, MeleeWeaponDefinition katana)
        {
            bool hasStrike = katana != null && state.ComboIndex < katana.Actions.Count;

            if (hasStrike == false)
                return ClearAction(state);

            if (IsPhaseOver(state, tick) == false)
                return state;

            CombatActionTiming action = katana.Actions[state.ComboIndex];
            uint nextTick = tick + 1u;

            return (CombatActionPhase)state.ActionPhaseIndex switch
            {
                CombatActionPhase.Windup => StartPhase(state, CombatActionPhase.Active, nextTick, action.ActiveTicks),

                CombatActionPhase.Active => StartPhase(state, CombatActionPhase.Recovery, nextTick, action.RecoveryTicks),

                CombatActionPhase.Recovery => StartPhase(state, CombatActionPhase.Finish, nextTick, action.FinishTicks),

                _ => ClearAction(state)
            };
        }

        /// <remarks>Удержание натягивает лук до предела; отпускание либо отменяет выстрел, либо выпускает стрелу.</remarks>
        private static PlayerSimulationState AdvanceBow(PlayerSimulationState state, InputCommand input, uint tick, BowWeaponDefinition bow)
        {
            if (bow == null)
                return ClearAction(state);

            if (CombatActionStateMachine.IsDrawingBow(state))
                return AdvanceBowDraw(state, input, tick, bow);

            if (state.ActionPhaseIndex == (byte)CombatActionPhase.Release)
                return AdvanceBowRelease(state, tick, bow);

            return IsPhaseOver(state, tick) ? ClearAction(state) : state;
        }

        private static PlayerSimulationState AdvanceBowDraw(PlayerSimulationState state, InputCommand input, uint tick, BowWeaponDefinition bow)
        {
            bool isAttackHeld = (input.HeldButtons & PlayerInputButtons.PrimaryAttack) != PlayerInputButtons.None;

            if (isAttackHeld == false)
            {
                if (BowDraw.IsReleasedEarly(bow, state.ActionStartedAtTick, tick))
                    return ClearAction(state);

                return StartPhase(state, CombatActionPhase.Release, tick, bow.ReleaseTicks);
            }

            bool isFullyDrawn = BowDraw.DrawTicks(bow, state.ActionStartedAtTick, tick) >= (uint)bow.MaxDrawTicks;

            if (isFullyDrawn)
                state.ActionPhaseIndex = (byte)CombatActionPhase.Hold;

            return state;
        }

        private static PlayerSimulationState AdvanceBowRelease(PlayerSimulationState state, uint tick, BowWeaponDefinition bow)
        {
            if (IsPhaseOver(state, tick) == false)
                return state;

            return StartPhase(state, CombatActionPhase.Recovery, tick + 1u, bow.RecoveryTicks);
        }

        private static PlayerSimulationState AdvanceAbility(PlayerSimulationState state, uint tick, AbilitySlots abilities)
        {
            AbilityDefinition definition = abilities.At(state.ComboIndex);

            if (definition == null)
                return ClearAction(state);

            if (IsPhaseOver(state, tick) == false)
                return state;

            uint nextTick = tick + 1u;

            return (CombatActionPhase)state.ActionPhaseIndex switch
            {
                CombatActionPhase.Windup => StartPhase(state, CombatActionPhase.Active, nextTick, definition.ActiveTicks),

                CombatActionPhase.Active => StartPhase(state, CombatActionPhase.Recovery, nextTick, definition.RecoveryTicks),

                _ => ClearAction(state)
            };
        }

        private static bool IsPhaseOver(PlayerSimulationState state, uint tick)
        {
            return tick + 1u >= state.ActionPhaseEndsAtTick;
        }

        private static PlayerSimulationState StartPhase(PlayerSimulationState state, CombatActionPhase phase, uint startedAtTick, int durationTicks)
        {
            state.ActionPhaseIndex = (byte)phase;
            state.ActionPhaseStartedAtTick = startedAtTick;
            state.ActionPhaseEndsAtTick = startedAtTick + (uint)durationTicks;

            return state;
        }

        private static PlayerSimulationState ClearAction(PlayerSimulationState state)
        {
            state.ActionId = (ushort)CombatActionId.None;
            state.ActionPhaseIndex = (byte)CombatActionPhase.Neutral;
            state.ActionPhaseStartedAtTick = 0u;
            state.ActionPhaseEndsAtTick = 0u;
            state.ActionStartedAtTick = 0u;
            state.ComboIndex = 0;
            state.LockedYaw = 0f;
            state.ActionClaimedTick = 0u;
            state.ActionRequestId = 0;
            state.ActionTargetNetworkId = AimedTargetRules.NO_TARGET;
            state.DodgeIFramesUntilTick = 0u;

            return state;
        }
    }
}
