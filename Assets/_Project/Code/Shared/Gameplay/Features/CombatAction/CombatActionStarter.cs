using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Запускает из буфера рывок, способность или действие выбранного оружия.</summary>
    public static class CombatActionStarter
    {
        private const byte FIRST_COMBO_INDEX = 0;
        private const uint OPEN_ENDED_PHASE = 0u;

        public static PlayerSimulationState TryStart(
            PlayerSimulationState state,
            InputCommand input,
            DodgeDefinition dodge,
            MeleeWeaponDefinition katana,
            BowWeaponDefinition bow,
            AbilitySlots abilities,
            IAimTargetFilter aimTargets = null
        )
        {
            bool hasExpired = input.ClaimedTick >= state.BufferedInputUntilTick;
            bool isEmpty = state.BufferedButtons == PlayerInputButtons.None;

            if (hasExpired || isEmpty)
            {
                state.BufferedButtons = PlayerInputButtons.None;
                state.BufferedActionYaw = 0f;

                return state;
            }

            if (state.BufferedButtons == PlayerInputButtons.Dodge)
                return TryStartDodge(state, input, dodge);

            int abilitySlot = AbilityRules.SlotOf(state.BufferedButtons);

            if (abilitySlot != AbilityRules.NO_SLOT)
                return TryStartAbility(state, input, abilities, abilitySlot, aimTargets);

            if (state.BufferedButtons != PlayerInputButtons.PrimaryAttack)
                return state;

            if (state.EquippedWeaponId == (ushort)CombatActionId.Bow)
                return TryStartBow(state, input, bow);

            return TryStartKatana(state, input, katana);
        }

        /// <summary>Рывок отменяет любое действие, кроме прерывания и смерти, а катану — только в отходе и фиксации.</summary>
        public static bool CanStartDodge(PlayerSimulationState state)
        {
            bool isStaggered = state.ActionPhaseIndex == (byte)CombatActionPhase.Stagger;
            bool isDead = state.ActionPhaseIndex == (byte)CombatActionPhase.Dead;

            if (isStaggered || isDead)
                return false;

            bool isRecovering = state.ActionPhaseIndex == (byte)CombatActionPhase.Recovery;
            bool isFinishing = state.ActionPhaseIndex == (byte)CombatActionPhase.Finish;

            return (CombatActionId)state.ActionId switch
            {
                CombatActionId.None => true,

                CombatActionId.Katana => isRecovering || isFinishing,

                CombatActionId.Ability => isRecovering,

                _ => state.ActionId == (ushort)CombatActionId.Bow
            };
        }

        private static PlayerSimulationState TryStartDodge(PlayerSimulationState state, InputCommand input, DodgeDefinition dodge)
        {
            if (CanStartDodge(state) == false)
                return state;

            if (state.Stamina < dodge.StaminaCost)
            {
                state.BufferedButtons = PlayerInputButtons.None;

                return state;
            }

            uint endsAtTick = input.ClaimedTick + (uint)dodge.DurationTicks;
            uint regenBlockedUntilTick = input.ClaimedTick + (uint)dodge.StaminaRegenBlockTicks;

            state = WithStartedAction(state, input, CombatActionId.Dodge, CombatActionPhase.Dodge, endsAtTick, FIRST_COMBO_INDEX);
            state.Stamina -= dodge.StaminaCost;
            state.StaminaRegenBlockedUntilTick = math.max(state.StaminaRegenBlockedUntilTick, regenBlockedUntilTick);
            state.DodgeIFramesUntilTick = input.ClaimedTick + (uint)dodge.IframeEndTick;

            return state;
        }

        private static PlayerSimulationState TryStartKatana(PlayerSimulationState state, InputCommand input, MeleeWeaponDefinition katana)
        {
            if (CanStartKatana(state, input.ClaimedTick, katana) == false)
                return state;

            int comboIndex = NextKatanaComboIndex(state, katana);
            CombatActionTiming action = katana.Actions[comboIndex];
            uint endsAtTick = input.ClaimedTick + (uint)action.WindupTicks;

            return WithStartedAction(state, input, CombatActionId.Katana, CombatActionPhase.Windup, endsAtTick, (byte)comboIndex);
        }

        /// <remarks>
        /// Способность стартует только из чистого состояния: ни атаку, ни рывок она не отменяет.
        /// Таргетная без цели под перекрестием не стартует вовсе, и нажатие пропадает, как
        /// при пустом слоте: в буфере оно перебивало бы атаку по приоритету, а цель, случайно
        /// попавшая под перекрестие позже, получила бы метку, в которую игрок не целился.
        /// </remarks>
        private static PlayerSimulationState TryStartAbility(
            PlayerSimulationState state,
            InputCommand input,
            AbilitySlots abilities,
            int slot,
            IAimTargetFilter aimTargets
        )
        {
            bool hasCleanState = state.ActionId == (ushort)CombatActionId.None
                && state.ActionPhaseIndex != (byte)CombatActionPhase.Stagger
                && state.ActionPhaseIndex != (byte)CombatActionPhase.Dead;

            if (hasCleanState == false)
                return state;

            if (AbilityRules.CanUse(state, abilities, slot) == false)
                return CombatInputBufferFiller.Clear(state);

            AbilityDefinition definition = abilities.At(slot);

            if (AimedTargetRules.CanStart(definition, state.Movement.Position, input, aimTargets) == false)
                return CombatInputBufferFiller.Clear(state);

            uint endsAtTick = input.ClaimedTick + (uint)definition.WindupTicks;
            state = AbilityRules.Use(state, definition, slot, input.ClaimedTick);
            state = WithStartedAction(state, input, CombatActionId.Ability, CombatActionPhase.Windup, endsAtTick, (byte)slot);
            state.ActionTargetNetworkId = AimedTargetRules.TargetOf(definition, input);

            return state;
        }

        private static PlayerSimulationState TryStartBow(PlayerSimulationState state, InputCommand input, BowWeaponDefinition bow)
        {
            bool canDraw = bow != null && state.ActionId == (ushort)CombatActionId.None;

            if (canDraw == false)
                return state;

            return WithStartedAction(state, input, CombatActionId.Bow, CombatActionPhase.Draw, OPEN_ENDED_PHASE, FIRST_COMBO_INDEX);
        }

        private static PlayerSimulationState WithStartedAction(
            PlayerSimulationState state,
            InputCommand input,
            CombatActionId action,
            CombatActionPhase phase,
            uint phaseEndsAtTick,
            byte comboIndex
        )
        {
            state.ActionId = (ushort)action;
            state.ActionPhaseIndex = (byte)phase;
            state.ActionPhaseStartedAtTick = input.ClaimedTick;
            state.ActionPhaseEndsAtTick = phaseEndsAtTick;
            state.ActionStartedAtTick = input.ClaimedTick;
            state.ActionInstanceId++;
            state.ComboIndex = comboIndex;
            state.LockedYaw = state.BufferedActionYaw;
            state.ActionClaimedTick = input.ClaimedTick;
            state.ActionRequestId = input.RequestId;
            state.ActionTargetNetworkId = AimedTargetRules.NO_TARGET;
            state.DodgeIFramesUntilTick = 0u;

            return CombatInputBufferFiller.Clear(state);
        }

        /// <remarks>Новый удар — только из нейтрали или в окне продолжения в конце фиксации прошлого.</remarks>
        private static bool CanStartKatana(PlayerSimulationState state, uint tick, MeleeWeaponDefinition katana)
        {
            bool hasStrikes = katana != null && katana.Actions.Count > 0;

            if (hasStrikes == false)
                return false;

            if (state.ActionId == (ushort)CombatActionId.None)
                return true;

            bool isFinishingStrike = state.ActionId == (ushort)CombatActionId.Katana
                && state.ActionPhaseIndex == (byte)CombatActionPhase.Finish;

            if (isFinishingStrike == false || state.ComboIndex >= katana.Actions.Count)
                return false;

            CombatActionTiming action = katana.Actions[state.ComboIndex];
            uint continueStartsAtTick = state.ActionPhaseEndsAtTick - (uint)action.ContinueWindowTicks;

            return tick >= continueStartsAtTick;
        }

        /// <remarks>Исчерпанная связка начинается заново, а не съедает нажатие.</remarks>
        private static int NextKatanaComboIndex(PlayerSimulationState state, MeleeWeaponDefinition katana)
        {
            if (state.ActionId != (ushort)CombatActionId.Katana)
                return FIRST_COMBO_INDEX;

            int next = state.ComboIndex + 1;

            return next < katana.Actions.Count ? next : FIRST_COMBO_INDEX;
        }
    }
}
