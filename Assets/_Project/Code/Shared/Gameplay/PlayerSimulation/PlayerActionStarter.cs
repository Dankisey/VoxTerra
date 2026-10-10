using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Запускает из буфера рывок, способность или действие выбранного оружия.</summary>
    /// <remarks>
    /// Отказ тоже может поменять состояние: истёкший буфер и нажатие, которое уже не сработает
    /// (пустой слот, нет стамины, нет цели), сбрасываются, чтобы не перебить следующее.
    /// </remarks>
    public static class PlayerActionStarter
    {
        private const byte FIRST_COMBO_INDEX = 0;

        public static bool TryStart(
            ref PlayerSimulationState state,
            InputCommand input,
            PlayerCombatContent combatContent
        )
        {
            bool hasExpired = input.ClaimedTick >= state.BufferedInputUntilTick;
            bool isEmpty = state.BufferedButtons == PlayerInputButtons.None;

            if (hasExpired || isEmpty)
            {
                state.BufferedButtons = PlayerInputButtons.None;
                state.BufferedActionYaw = 0f;

                return false;
            }

            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(state.IsDead, state.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            if (capabilities.CanPerformCombatActions == false)
                return false;

            if (state.BufferedButtons == PlayerInputButtons.Dodge)
                return TryStartDodge(ref state, input, combatContent.Dodge);

            int abilitySlot = AbilityRules.SlotOf(state.BufferedButtons);

            if (abilitySlot != AbilityRules.NO_SLOT)
                return TryStartAbility(ref state, input, combatContent.Abilities, abilitySlot, combatContent.AimTargets);

            if (state.BufferedButtons != PlayerInputButtons.PrimaryAttack)
                return false;

            if (state.EquippedWeaponId == (ushort)CombatActionId.Bow)
                return TryStartBow(ref state, input, combatContent.Bow);

            return TryStartKatana(ref state, input, combatContent.Katana);
        }

        /// <summary>Рывок отменяет любое действие, кроме прерывания и смерти, а катану — только в отходе и фиксации.</summary>
        /// <remarks>В воде рывка нет: оттолкнуться не от чего.</remarks>
        public static bool CanStartDodge(PlayerSimulationState state)
        {
            CombatActionState action = state.Action;
            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(state.IsDead, action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            if (capabilities.CanPerformLandOnlyActions == false)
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

        private static bool TryStartDodge(ref PlayerSimulationState state, InputCommand input, DodgeDefinition dodge)
        {
            if (CanStartDodge(state) == false)
                return false;

            if (state.Stamina < dodge.StaminaCost)
            {
                state.BufferedButtons = PlayerInputButtons.None;

                return false;
            }

            uint endsAtTick = input.ClaimedTick + (uint)dodge.DurationTicks;
            uint regenBlockedUntilTick = input.ClaimedTick + (uint)dodge.StaminaRegenBlockTicks;

            CombatActionState dodgeAction = CombatActionStateMachine.Started(state.Action, CombatActionId.Dodge, CombatActionPhase.Dodge, input.ClaimedTick, endsAtTick);
            state = WithStartedAction(state, input, dodgeAction, FIRST_COMBO_INDEX);
            state.Stamina -= dodge.StaminaCost;
            state.StaminaRegenBlockedUntilTick = math.max(state.StaminaRegenBlockedUntilTick, regenBlockedUntilTick);

            return true;
        }

        private static bool TryStartKatana(ref PlayerSimulationState state, InputCommand input, MeleeWeaponDefinition katana)
        {
            if (CanStartKatana(state, input.ClaimedTick, katana) == false)
                return false;

            int comboIndex = NextKatanaComboIndex(state, katana);
            CombatActionDefinition strike = katana.StrikeActionAt(comboIndex);

            if (ActionInputRules.StartsOnPress(strike) == false || CanStartHere(state, strike) == false)
                return false;

            state = WithStartedCombatAction(state, input, CombatActionId.Katana, strike, (byte)comboIndex);

            return true;
        }

        /// <remarks>
        /// Способность стартует только из чистого состояния: ни атаку, ни рывок она не отменяет.
        /// Таргетная без цели под перекрестием не стартует вовсе, и нажатие пропадает, как
        /// при пустом слоте: в буфере оно перебивало бы атаку по приоритету, а цель, случайно
        /// попавшая под перекрестие позже, получила бы метку, в которую игрок не целился.
        /// </remarks>
        private static bool TryStartAbility(
            ref PlayerSimulationState state,
            InputCommand input,
            AbilitySlots abilities,
            int slot,
            IAimTargetFilter aimTargets
        )
        {
            if (CombatActionStateMachine.CanStartAction(state.Action) == false)
                return false;

            if (AbilityRules.CanUse(state, abilities, slot) == false)
                return ClearBufferAndRefuse(ref state);

            AbilityDefinition definition = abilities.At(slot);

            if (ActionInputRules.StartsOnPress(definition) == false)
                return ClearBufferAndRefuse(ref state);

            if (AimedTargetRules.CanStart(definition, state.Movement.Position, input, aimTargets) == false)
                return ClearBufferAndRefuse(ref state);

            state = AbilityRules.Use(state, definition, slot, input.ClaimedTick);
            state = WithStartedCombatAction(state, input, CombatActionId.Ability, definition, (byte)slot);
            state.ActionTargetNetworkId = AimedTargetRules.TargetOf(definition, input);

            return true;
        }

        private static bool ClearBufferAndRefuse(ref PlayerSimulationState state)
        {
            state = PlayerInputBufferFiller.Clear(state);

            return false;
        }

        /// <remarks>Выстрел лука — боевое действие с зарядом: он начинается натяжением и ждёт отпускания.</remarks>
        private static bool TryStartBow(ref PlayerSimulationState state, InputCommand input, BowWeaponDefinition bow)
        {
            CombatActionDefinition shot = bow == null ? null : bow.Shot;
            bool canShoot = ActionInputRules.StartsOnPress(shot)
                && CombatActionStateMachine.CanStartAction(state.Action)
                && CanStartHere(state, shot);

            if (canShoot == false)
                return false;

            state = WithStartedCombatAction(state, input, CombatActionId.Bow, shot, FIRST_COMBO_INDEX);

            return true;
        }

        private static PlayerSimulationState WithStartedCombatAction(
            PlayerSimulationState state,
            InputCommand input,
            CombatActionId actionId,
            CombatActionDefinition definition,
            byte comboIndex
        )
        {
            CombatActionState started = CombatActionStateMachine.StartedAction(state.Action, actionId, definition, input.ClaimedTick);

            return WithStartedAction(state, input, started, comboIndex);
        }

        private static PlayerSimulationState WithStartedAction(PlayerSimulationState state, InputCommand input, CombatActionState started, byte comboIndex)
        {
            state.Action = started
                .WithComboIndex(comboIndex)
                .WithLockedYaw(state.BufferedActionYaw)
                .WithRequestId(input.RequestId);
            state.ActionTargetNetworkId = AimedTargetRules.NO_TARGET;

            return PlayerInputBufferFiller.Clear(state);
        }

        /// <summary>Пускает ли место, где стоит игрок, это действие: в воде — только годное для воды.</summary>
        private static bool CanStartHere(PlayerSimulationState state, CombatActionDefinition action)
        {
            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(state.IsDead, state.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            return CharacterCapabilityRules.CanStart(capabilities, action);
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
