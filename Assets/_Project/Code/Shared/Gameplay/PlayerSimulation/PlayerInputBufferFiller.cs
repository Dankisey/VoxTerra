using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Кладёт нажатие в буфер боевого ввода, не давая слабому приоритету стереть сильный.</summary>
    /// <remarks>
    /// Буфер нужен, чтобы нажатие, сделанное раньше окна продолжения, его дождалось.
    /// Приоритет: рывок, затем способности, затем атака.
    /// </remarks>
    public static class PlayerInputBufferFiller
    {
        /// <summary>
        /// Запрос от удержания живёт один тик: удержание обязано перестать работать в тот же миг,
        /// когда кнопку отпустили.
        /// </summary>
        private const uint HOLD_REPEAT_BUFFER_TICKS = 1u;

        private const int DODGE_PRIORITY = 0;
        private const int ABILITY_PRIORITY = 1;
        private const int ATTACK_PRIORITY = 2;

        private const PlayerInputButtons ANY_ABILITY =
            PlayerInputButtons.AbilityOne | PlayerInputButtons.AbilityTwo | PlayerInputButtons.AbilityThree;

        /// <param name="playingAction">Боевое действие, которое идёт сейчас; его правила удержания решают, продолжает ли удержание связку.</param>
        public static PlayerSimulationState Fill(PlayerSimulationState state, InputCommand input, uint bufferTicks, CombatActionDefinition playingAction)
        {
            bool hasExpired = input.ClaimedTick >= state.BufferedInputUntilTick;

            if (hasExpired)
            {
                state.BufferedButtons = PlayerInputButtons.None;
                state.BufferedActionYaw = 0f;
            }

            PlayerInputButtons pressed = HighestPriorityButton(input.PressedButtons);
            bool isHoldRepeat = pressed == PlayerInputButtons.None && IsEmpty(state) && IsHoldingTheCombo(state, input, playingAction);

            if (isHoldRepeat)
                pressed = PlayerPlayingAction.ButtonOf(state.Action);

            if (pressed == PlayerInputButtons.None)
                return state;

            bool isAtLeastAsImportant = IsEmpty(state) || PriorityOf(pressed) <= PriorityOf(state.BufferedButtons);

            if (isAtLeastAsImportant == false)
                return state;

            bool isCombatMode = CombatModeRules.IsActive(state.CombatModeUntilTick, input.ClaimedTick);
            uint lifetimeTicks = isHoldRepeat ? HOLD_REPEAT_BUFFER_TICKS : bufferTicks;

            float3 inputDirection = MovementStep.WorldDirectionOf(input.MoveAxis, input.Yaw);

            state.BufferedButtons = pressed;
            state.BufferedInputUntilTick = input.ClaimedTick + lifetimeTicks;
            state.BufferedActionYaw = ActionYaw(pressed, inputDirection, state.Movement.Yaw, input.Yaw, isCombatMode);

            return state;
        }

        public static PlayerSimulationState Clear(PlayerSimulationState state)
        {
            state.BufferedButtons = PlayerInputButtons.None;
            state.BufferedInputUntilTick = 0u;
            state.BufferedActionYaw = 0f;

            return state;
        }

        private static bool IsEmpty(PlayerSimulationState state)
        {
            return state.BufferedButtons == PlayerInputButtons.None;
        }

        /// <remarks>
        /// Удержание наполняет только пустой буфер и только на тик: кнопка физически зажата ещё
        /// несколько тиков после клика, и иначе одиночный клик давал два удара. Начать связку
        /// удержанием нельзя: правило «продолжать связку» живёт в идущем действии, а у лука
        /// то же удержание по его правилам копит заряд.
        /// </remarks>
        private static bool IsHoldingTheCombo(PlayerSimulationState state, InputCommand input, CombatActionDefinition playingAction)
        {
            bool continuesOnHold = ActionInputRules.ContinuesComboOnHold(playingAction);
            bool isButtonHeld = PlayerPlayingAction.IsButtonHeld(input, state.Action);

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

        /// <remarks>
        /// Рывок идёт по направлению движения, а стоя в бою — от взгляда назад. Всё остальное
        /// бьёт туда, куда смотрит камера, в любом режиме: действие само включает бой, и тело
        /// в тот же тик разворачивается к взгляду, поэтому курс бега развёл бы удар и позу.
        /// </remarks>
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
