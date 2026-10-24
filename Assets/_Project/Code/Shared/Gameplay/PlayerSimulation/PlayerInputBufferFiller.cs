using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    public sealed class PlayerInputBufferFiller
    {
        private const uint HOLD_REPEAT_BUFFER_TICKS = 1u;

        private const int DODGE_PRIORITY = 0;
        private const int ABILITY_PRIORITY = 1;
        private const int ATTACK_PRIORITY = 2;

        private const PlayerInputButtons ANY_ABILITY =
            PlayerInputButtons.AbilityOne | PlayerInputButtons.AbilityTwo | PlayerInputButtons.AbilityThree;
        private readonly ActionInputRules _actionInputRules;
        private readonly CombatModeRules _combatModeRules;
        private readonly MovementStep _movementStep;
        private readonly PlayerPlayingAction _playerPlayingAction;

        public PlayerInputBufferFiller(
            ActionInputRules actionInputRulesDependency,
            CombatModeRules combatModeRulesDependency,
            MovementStep movementStepDependency,
            PlayerPlayingAction playerPlayingActionDependency
        )
        {
            _actionInputRules = actionInputRulesDependency;
            _combatModeRules = combatModeRulesDependency;
            _movementStep = movementStepDependency;
            _playerPlayingAction = playerPlayingActionDependency;
        }

        public PlayerSimulationState Fill(PlayerSimulationState state, InputCommand input, uint bufferTicks, CombatActionDefinition playingAction)
        {
            bool hasExpired = input.ClaimedTick >= state.Combat.BufferedInputUntilTick;

            if (hasExpired)
            {
                state.Combat.BufferedButtons = PlayerInputButtons.None;
                state.Combat.BufferedActionYaw = 0f;
            }

            PlayerInputButtons pressed = HighestPriorityButton(input.PressedButtons);
            bool isHoldRepeat = pressed == PlayerInputButtons.None && IsEmpty(state) && IsHoldingTheCombo(state, input, playingAction);

            if (isHoldRepeat)
                pressed = _playerPlayingAction.ButtonOf(state.Combat.Action);

            if (pressed == PlayerInputButtons.None)
                return state;

            bool isAtLeastAsImportant = IsEmpty(state) || PriorityOf(pressed) <= PriorityOf(state.Combat.BufferedButtons);

            if (isAtLeastAsImportant == false)
                return state;

            bool isCombatMode = _combatModeRules.IsActive(state.CombatModeUntilTick, input.ClaimedTick);
            uint lifetimeTicks = isHoldRepeat ? HOLD_REPEAT_BUFFER_TICKS : bufferTicks;

            float3 inputDirection = _movementStep.WorldDirectionOf(input.MoveAxis, input.Yaw);

            state.Combat.BufferedButtons = pressed;
            state.Combat.BufferedInputUntilTick = input.ClaimedTick + lifetimeTicks;
            state.Combat.BufferedActionYaw = ActionYaw(pressed, inputDirection, state.Movement.Yaw, input.Yaw, isCombatMode);

            return state;
        }

        public PlayerSimulationState Clear(PlayerSimulationState state)
        {
            state.Combat.BufferedButtons = PlayerInputButtons.None;
            state.Combat.BufferedInputUntilTick = 0u;
            state.Combat.BufferedActionYaw = 0f;

            return state;
        }

        private bool IsEmpty(PlayerSimulationState state)
        {
            return state.Combat.BufferedButtons == PlayerInputButtons.None;
        }

        private bool IsHoldingTheCombo(PlayerSimulationState state, InputCommand input, CombatActionDefinition playingAction)
        {
            bool continuesOnHold = _actionInputRules.ContinuesComboOnHold(playingAction);
            bool isButtonHeld = _playerPlayingAction.IsButtonHeld(input, state.Combat.Action);

            return continuesOnHold && isButtonHeld;
        }

        private PlayerInputButtons HighestPriorityButton(PlayerInputButtons buttons)
        {
            if (HasButton(buttons, PlayerInputButtons.Dodge))
                return PlayerInputButtons.Dodge;

            if (HasButton(buttons, PlayerInputButtons.AbilityOne))
                return PlayerInputButtons.AbilityOne;

            if (HasButton(buttons, PlayerInputButtons.AbilityTwo))
                return PlayerInputButtons.AbilityTwo;

            if (HasButton(buttons, PlayerInputButtons.AbilityThree))
                return PlayerInputButtons.AbilityThree;

            if (HasButton(buttons, PlayerInputButtons.PrimaryAttack))
                return PlayerInputButtons.PrimaryAttack;

            return PlayerInputButtons.None;
        }

        private bool HasButton(PlayerInputButtons buttons, PlayerInputButtons button)
        {
            return (buttons & button) != PlayerInputButtons.None;
        }

        private int PriorityOf(PlayerInputButtons button)
        {
            if (button == PlayerInputButtons.Dodge)
                return DODGE_PRIORITY;

            return HasButton(button, ANY_ABILITY) ? ABILITY_PRIORITY : ATTACK_PRIORITY;
        }

        private float ActionYaw(PlayerInputButtons button, float3 direction, float bodyYaw, float lookYaw, bool isCombatMode)
        {
            if (button != PlayerInputButtons.Dodge)
                return lookYaw;

            bool hasDirection = HasHorizontalDirection(direction);

            if (hasDirection)
                return YawOf(direction);

            return isCombatMode ? lookYaw + math.PI : bodyYaw;
        }

        private bool HasHorizontalDirection(float3 direction)
        {
            float horizontalLengthSquared = direction.x * direction.x + direction.z * direction.z;

            return horizontalLengthSquared > math.EPSILON;
        }

        private float YawOf(float3 direction)
        {
            return math.atan2(direction.x, direction.z);
        }
    }
}
