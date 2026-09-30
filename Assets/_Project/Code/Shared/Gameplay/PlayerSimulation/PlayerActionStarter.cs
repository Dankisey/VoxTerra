using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Запускает из буфера рывок, способность или действие выбранного оружия.</summary>
    public static class PlayerActionStarter
    {
        private const byte FIRST_COMBO_INDEX = 0;
        private const uint OPEN_ENDED_PHASE = 0u;

        /// <summary>Лук и рывок боевыми действиями ещё не стали: номера определения у них нет.</summary>
        private const ushort NO_DEFINITION = 0;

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
            CombatActionState action = state.Action;
            bool isStaggered = CombatActionStateMachine.IsStaggered(action);
            bool isDead = CombatActionStateMachine.IsDead(action);

            if (isStaggered || isDead)
                return false;

            bool isRecovering = action.PhaseIndex == (byte)CombatActionPhase.Recovery;
            bool isFinishing = action.PhaseIndex == (byte)CombatActionPhase.Finish;

            return (CombatActionId)action.ActionId switch
            {
                CombatActionId.None => true,

                CombatActionId.Katana => isRecovering || isFinishing,

                CombatActionId.Ability => isRecovering,

                _ => action.ActionId == (ushort)CombatActionId.Bow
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

            state = WithStartedAction(state, input, CombatActionId.Dodge, CombatActionPhase.Dodge, endsAtTick, FIRST_COMBO_INDEX, NO_DEFINITION);
            state.Stamina -= dodge.StaminaCost;
            state.StaminaRegenBlockedUntilTick = math.max(state.StaminaRegenBlockedUntilTick, regenBlockedUntilTick);

            return state;
        }

        private static PlayerSimulationState TryStartKatana(PlayerSimulationState state, InputCommand input, MeleeWeaponDefinition katana)
        {
            if (CanStartKatana(state, input.ClaimedTick, katana) == false)
                return state;

            int comboIndex = NextKatanaComboIndex(state, katana);
            CombatActionDefinition strike = katana.StrikeActionAt(comboIndex);

            if (strike == null)
                return state;

            uint endsAtTick = input.ClaimedTick + (uint)strike.WindupTicks;

            return WithStartedAction(state, input, CombatActionId.Katana, CombatActionPhase.Windup, endsAtTick, (byte)comboIndex, strike.Id);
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
            if (CombatActionStateMachine.CanStartAction(state.Action) == false)
                return state;

            if (AbilityRules.CanUse(state, abilities, slot) == false)
                return PlayerInputBufferFiller.Clear(state);

            AbilityDefinition definition = abilities.At(slot);

            if (AimedTargetRules.CanStart(definition, state.Movement.Position, input, aimTargets) == false)
                return PlayerInputBufferFiller.Clear(state);

            uint endsAtTick = input.ClaimedTick + (uint)definition.WindupTicks;
            state = AbilityRules.Use(state, definition, slot, input.ClaimedTick);
            state = WithStartedAction(state, input, CombatActionId.Ability, CombatActionPhase.Windup, endsAtTick, (byte)slot, definition.Id);
            state.ActionTargetNetworkId = AimedTargetRules.TargetOf(definition, input);

            return state;
        }

        private static PlayerSimulationState TryStartBow(PlayerSimulationState state, InputCommand input, BowWeaponDefinition bow)
        {
            bool canDraw = bow != null && CombatActionStateMachine.CanStartAction(state.Action);

            if (canDraw == false)
                return state;

            return WithStartedAction(state, input, CombatActionId.Bow, CombatActionPhase.Draw, OPEN_ENDED_PHASE, FIRST_COMBO_INDEX, NO_DEFINITION);
        }

        private static PlayerSimulationState WithStartedAction(
            PlayerSimulationState state,
            InputCommand input,
            CombatActionId actionId,
            CombatActionPhase phase,
            uint phaseEndsAtTick,
            byte comboIndex,
            ushort definitionId
        )
        {
            state.Action = CombatActionStateMachine.Started(state.Action, actionId, phase, input.ClaimedTick, phaseEndsAtTick)
                .WithDefinitionId(definitionId)
                .WithComboIndex(comboIndex)
                .WithLockedYaw(state.BufferedActionYaw)
                .WithRequestId(input.RequestId);
            state.ActionTargetNetworkId = AimedTargetRules.NO_TARGET;

            return PlayerInputBufferFiller.Clear(state);
        }

        /// <remarks>Новый удар — только из покоя или в окне продолжения в конце фиксации прошлого.</remarks>
        private static bool CanStartKatana(PlayerSimulationState state, uint tick, MeleeWeaponDefinition katana)
        {
            bool hasStrikes = katana != null && katana.Strikes.Count > 0;

            if (hasStrikes == false)
                return false;

            CombatActionState action = state.Action;

            if (CombatActionStateMachine.CanStartAction(action))
                return true;

            bool isFinishingStrike = action.ActionId == (ushort)CombatActionId.Katana
                && action.PhaseIndex == (byte)CombatActionPhase.Finish;

            if (isFinishingStrike == false || action.ComboIndex >= katana.Strikes.Count)
                return false;

            ComboStrike strike = katana.Strikes[action.ComboIndex];

            if (strike == null)
                return false;

            uint continueStartsAtTick = action.PhaseEndsAtTick - (uint)strike.ContinueWindowTicks;

            return tick >= continueStartsAtTick;
        }

        /// <remarks>Исчерпанная связка начинается заново, а не съедает нажатие.</remarks>
        private static int NextKatanaComboIndex(PlayerSimulationState state, MeleeWeaponDefinition katana)
        {
            if (state.Action.ActionId != (ushort)CombatActionId.Katana)
                return FIRST_COMBO_INDEX;

            int next = state.Action.ComboIndex + 1;

            return next < katana.Strikes.Count ? next : FIRST_COMBO_INDEX;
        }
    }
}
