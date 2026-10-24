using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    public static class PlayerInputBufferFiller
    {
        private const uint HOLD_REPEAT_BUFFER_TICKS = 1u;

        private const int DODGE_PRIORITY = 0;
        private const int ABILITY_PRIORITY = 1;
        private const int ATTACK_PRIORITY = 2;

        private const PlayerInputButtons ANY_ABILITY =
            PlayerInputButtons.AbilityOne | PlayerInputButtons.AbilityTwo | PlayerInputButtons.AbilityThree;

        public static PlayerSimulationState Fill(PlayerSimulationState state, InputCommand input, uint bufferTicks, CombatActionDefinition playingAction)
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
                pressed = PlayerPlayingAction.ButtonOf(state.Combat.Action);

            if (pressed == PlayerInputButtons.None)
                return state;

            bool isAtLeastAsImportant = IsEmpty(state) || PriorityOf(pressed) <= PriorityOf(state.Combat.BufferedButtons);

            if (isAtLeastAsImportant == false)
                return state;

            bool isCombatMode = CombatModeRules.IsActive(state.CombatModeUntilTick, input.ClaimedTick);
            uint lifetimeTicks = isHoldRepeat ? HOLD_REPEAT_BUFFER_TICKS : bufferTicks;

            float3 inputDirection = MovementStep.WorldDirectionOf(input.MoveAxis, input.Yaw);

            state.Combat.BufferedButtons = pressed;
            state.Combat.BufferedInputUntilTick = input.ClaimedTick + lifetimeTicks;
            state.Combat.BufferedActionYaw = ActionYaw(pressed, inputDirection, state.Movement.Yaw, input.Yaw, isCombatMode);

            return state;
        }

        public static PlayerSimulationState Clear(PlayerSimulationState state)
        {
            state.Combat.BufferedButtons = PlayerInputButtons.None;
            state.Combat.BufferedInputUntilTick = 0u;
            state.Combat.BufferedActionYaw = 0f;

            return state;
        }

        private static bool IsEmpty(PlayerSimulationState state)
        {
            return state.Combat.BufferedButtons == PlayerInputButtons.None;
        }

        private static bool IsHoldingTheCombo(PlayerSimulationState state, InputCommand input, CombatActionDefinition playingAction)
        {
            bool continuesOnHold = ActionInputRules.ContinuesComboOnHold(playingAction);
            bool isButtonHeld = PlayerPlayingAction.IsButtonHeld(input, state.Combat.Action);

            return continuesOnHold && isButtonHeld;
        }

        private static PlayerInputButtons HighestPriorityButton(PlayerInputButtons buttons)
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

        private static bool HasButton(PlayerInputButtons buttons, PlayerInputButtons button)
        {
            return (buttons & button) != PlayerInputButtons.None;
        }

        private static int PriorityOf(PlayerInputButtons button)
        {
            if (button == PlayerInputButtons.Dodge)
                return DODGE_PRIORITY;

            return HasButton(button, ANY_ABILITY) ? ABILITY_PRIORITY : ATTACK_PRIORITY;
        }

        private static float ActionYaw(PlayerInputButtons button, float3 direction, float bodyYaw, float lookYaw, bool isCombatMode)
        {
            if (button != PlayerInputButtons.Dodge)
                return lookYaw;

            bool hasDirection = HasHorizontalDirection(direction);

            if (hasDirection)
                return YawOf(direction);

            return isCombatMode ? lookYaw + math.PI : bodyYaw;
        }

        private static bool HasHorizontalDirection(float3 direction)
        {
            float horizontalLengthSquared = direction.x * direction.x + direction.z * direction.z;

            return horizontalLengthSquared > math.EPSILON;
        }

        private static float YawOf(float3 direction)
        {
            return math.atan2(direction.x, direction.z);
        }
    }
}
