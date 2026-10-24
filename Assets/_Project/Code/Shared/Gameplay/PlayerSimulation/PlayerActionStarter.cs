using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    public sealed class PlayerActionStarter
    {
        private const byte FIRST_COMBO_INDEX = 0;
        private readonly AbilityRules _abilityRules;
        private readonly ActionInputRules _actionInputRules;
        private readonly AimedTargetRules _aimedTargetRules;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly PlayerInputBufferFiller _playerInputBufferFiller;

        public PlayerActionStarter(
            AbilityRules abilityRulesDependency,
            ActionInputRules actionInputRulesDependency,
            AimedTargetRules aimedTargetRulesDependency,
            CharacterCapabilityRules characterCapabilityRulesDependency,
            CombatActionStateMachine combatActionStateMachineDependency,
            PlayerInputBufferFiller playerInputBufferFillerDependency
        )
        {
            _abilityRules = abilityRulesDependency;
            _actionInputRules = actionInputRulesDependency;
            _aimedTargetRules = aimedTargetRulesDependency;
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _combatActionStateMachine = combatActionStateMachineDependency;
            _playerInputBufferFiller = playerInputBufferFillerDependency;
        }

        public bool TryStart(
            ref PlayerSimulationState state,
            InputCommand input,
            PlayerCombatContent combatContent
        )
        {
            bool hasExpired = input.ClaimedTick >= state.Combat.BufferedInputUntilTick;
            bool isEmpty = state.Combat.BufferedButtons == PlayerInputButtons.None;

            if (hasExpired || isEmpty)
            {
                state.Combat.BufferedButtons = PlayerInputButtons.None;
                state.Combat.BufferedActionYaw = 0f;

                return false;
            }

            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(state.Health.IsDead, state.Combat.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            if (capabilities.CanPerformCombatActions == false)
                return false;

            if (state.Combat.BufferedButtons == PlayerInputButtons.Dodge)
                return TryStartDodge(ref state, input, combatContent.Dodge);

            int abilitySlot = _abilityRules.SlotOf(state.Combat.BufferedButtons);

            if (abilitySlot != AbilityRules.NO_SLOT)
                return TryStartAbility(ref state, input, combatContent.Abilities, abilitySlot, combatContent.AimTargets);

            if (state.Combat.BufferedButtons != PlayerInputButtons.PrimaryAttack)
                return false;

            if (state.Combat.EquippedWeaponId == (ushort)CombatActionId.Bow)
                return TryStartBow(ref state, input, combatContent.Bow);

            return TryStartKatana(ref state, input, combatContent.Katana);
        }

        public bool CanStartDodge(PlayerSimulationState state)
        {
            CombatActionState action = state.Combat.Action;
            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(state.Health.IsDead, action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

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

        private bool TryStartDodge(ref PlayerSimulationState state, InputCommand input, DodgeDefinition dodge)
        {
            if (CanStartDodge(state) == false)
                return false;

            if (state.Stamina.Current < dodge.StaminaCost)
            {
                state.Combat.BufferedButtons = PlayerInputButtons.None;

                return false;
            }

            uint endsAtTick = input.ClaimedTick + (uint)dodge.DurationTicks;
            uint regenBlockedUntilTick = input.ClaimedTick + (uint)dodge.StaminaRegenBlockTicks;

            CombatActionState dodgeAction = _combatActionStateMachine.Started(state.Combat.Action, CombatActionId.Dodge, CombatActionPhase.Dodge, input.ClaimedTick, endsAtTick);
            state = WithStartedAction(state, input, dodgeAction, FIRST_COMBO_INDEX);
            state.Stamina.Current -= dodge.StaminaCost;
            state.Stamina.RegenBlockedUntilTick = math.max(state.Stamina.RegenBlockedUntilTick, regenBlockedUntilTick);

            return true;
        }

        private bool TryStartKatana(ref PlayerSimulationState state, InputCommand input, MeleeWeaponDefinition katana)
        {
            if (CanStartKatana(state, input.ClaimedTick, katana) == false)
                return false;

            int comboIndex = NextKatanaComboIndex(state, katana);
            CombatActionDefinition strike = katana.StrikeActionAt(comboIndex);

            if (_actionInputRules.StartsOnPress(strike) == false || CanStartHere(state, strike) == false)
                return false;

            state = WithStartedCombatAction(state, input, CombatActionId.Katana, strike, (byte)comboIndex);

            return true;
        }

        private bool TryStartAbility(
            ref PlayerSimulationState state,
            InputCommand input,
            AbilitySlots abilities,
            int slot,
            IAimTargetFilter aimTargets
        )
        {
            if (_combatActionStateMachine.CanStartAction(state.Combat.Action) == false)
                return false;

            if (_abilityRules.CanUse(state, abilities, slot) == false)
                return ClearBufferAndRefuse(ref state);

            AbilityDefinition definition = abilities.At(slot);

            if (_actionInputRules.StartsOnPress(definition) == false)
                return ClearBufferAndRefuse(ref state);

            if (_aimedTargetRules.CanStart(definition, state.Movement.Position, input, aimTargets) == false)
                return ClearBufferAndRefuse(ref state);

            state = _abilityRules.Use(state, definition, slot, input.ClaimedTick);
            state = WithStartedCombatAction(state, input, CombatActionId.Ability, definition, (byte)slot);
            state.Combat.ActionTargetNetworkId = _aimedTargetRules.TargetOf(definition, input);

            return true;
        }

        private bool ClearBufferAndRefuse(ref PlayerSimulationState state)
        {
            state = _playerInputBufferFiller.Clear(state);

            return false;
        }

        private bool TryStartBow(ref PlayerSimulationState state, InputCommand input, BowWeaponDefinition bow)
        {
            CombatActionDefinition shot = bow == null ? null : bow.Shot;
            bool canShoot = _actionInputRules.StartsOnPress(shot)
                && _combatActionStateMachine.CanStartAction(state.Combat.Action)
                && CanStartHere(state, shot);

            if (canShoot == false)
                return false;

            state = WithStartedCombatAction(state, input, CombatActionId.Bow, shot, FIRST_COMBO_INDEX);

            return true;
        }

        private PlayerSimulationState WithStartedCombatAction(
            PlayerSimulationState state,
            InputCommand input,
            CombatActionId actionId,
            CombatActionDefinition definition,
            byte comboIndex
        )
        {
            CombatActionState started = _combatActionStateMachine.StartedAction(state.Combat.Action, actionId, definition, input.ClaimedTick);

            return WithStartedAction(state, input, started, comboIndex);
        }

        private PlayerSimulationState WithStartedAction(PlayerSimulationState state, InputCommand input, CombatActionState started, byte comboIndex)
        {
            state.Combat.Action = started
                .WithComboIndex(comboIndex)
                .WithLockedYaw(state.Combat.BufferedActionYaw)
                .WithRequestId(input.RequestId);
            state.Combat.ActionTargetNetworkId = AimedTargetRules.NO_TARGET;

            return _playerInputBufferFiller.Clear(state);
        }

        private bool CanStartHere(PlayerSimulationState state, CombatActionDefinition action)
        {
            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(state.Health.IsDead, state.Combat.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            return _characterCapabilityRules.CanStart(capabilities, action);
        }

        private bool CanStartKatana(PlayerSimulationState state, uint tick, MeleeWeaponDefinition katana)
        {
            bool hasStrikes = katana != null && katana.Strikes.Count > 0;

            if (hasStrikes == false)
                return false;

            CombatActionState action = state.Combat.Action;

            if (_combatActionStateMachine.CanStartAction(action))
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

        private int NextKatanaComboIndex(PlayerSimulationState state, MeleeWeaponDefinition katana)
        {
            if (state.Combat.Action.ActionId != (ushort)CombatActionId.Katana)
                return FIRST_COMBO_INDEX;

            int next = state.Combat.Action.ComboIndex + 1;

            return next < katana.Strikes.Count ? next : FIRST_COMBO_INDEX;
        }
    }
}
