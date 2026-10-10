using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Действия владельца: буфер ввода, старт действия и продвижение его фаз.</summary>
    /// <remarks>
    /// Прослойка между вводом игрока и общей машиной фаз <c>CombatActionStateMachine</c>. Здесь
    /// живёт всё игроцкое — буфер, стамина, связка, выбор оружия, заряды слотов, — а сами фазы
    /// двигает общая машина. Каждое из трёх дел в своём классе — <see cref="PlayerInputBufferFiller"/>,
    /// <see cref="PlayerActionStarter"/>, <see cref="PlayerActionAdvancer"/>; здесь их общий вход.
    /// </remarks>
    public static class PlayerCombatActions
    {
        /// <summary>Окно по умолчанию; явный контекст может задавать другое.</summary>
        public const uint INPUT_BUFFER_TICKS = (uint)CombatCatalogData.DEFAULT_INPUT_BUFFER_TICKS;

        /// <remarks>Правила удержания читаются у действия, которое идёт сейчас: его находят по оружию и слотам.</remarks>
        public static PlayerSimulationState AcceptInput(
            PlayerSimulationState state,
            InputCommand input,
            PlayerCombatContent combatContent
        )
        {
            CombatActionDefinition playingAction = PlayerPlayingAction.Of(state.Action, combatContent.Katana, combatContent.Bow, combatContent.Abilities);

            return PlayerInputBufferFiller.Fill(state, input, combatContent.InputBufferTicks, playingAction);
        }

        /// <summary>Меняет два стартовых оружия только в нейтральном состоянии.</summary>
        public static PlayerSimulationState SwitchWeaponIfPressedAtRest(PlayerSimulationState state, InputCommand input)
        {
            bool wantsSwitch = (input.PressedButtons & PlayerInputButtons.SwitchWeapon) != PlayerInputButtons.None;
            bool isNeutral = state.Action.ActionId == (ushort)CombatActionId.None;
            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(state.IsDead, state.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            bool canSwitch = wantsSwitch && isNeutral && capabilities.CanPerformCombatActions;

            if (canSwitch == false)
                return state;

            bool holdsKatana = state.EquippedWeaponId == (ushort)CombatActionId.Katana;
            state.EquippedWeaponId = holdsKatana ? (ushort)CombatActionId.Bow : (ushort)CombatActionId.Katana;

            return state;
        }

        public static bool TryStartBufferedAction(
            ref PlayerSimulationState state,
            InputCommand input,
            PlayerCombatContent combatContent
        )
        {
            return PlayerActionStarter.TryStart(ref state, input, combatContent);
        }

        public static PlayerSimulationState Advance(
            PlayerSimulationState state,
            InputCommand input,
            uint tick,
            PlayerCombatContent combatContent
        )
        {
            return PlayerActionAdvancer.Advance(state, input, tick, combatContent);
        }

        /// <summary>Скорость, которой текущее действие заменяет обычное движение.</summary>
        public static float3 HorizontalVelocity(PlayerSimulationState state, float3 velocity, uint tick, DodgeDefinition dodge)
        {
            bool isDodging = state.Action.ActionId == (ushort)CombatActionId.Dodge && tick < state.Action.PhaseEndsAtTick;

            if (isDodging == false)
                return velocity;

            float3 forward = math.mul(quaternion.RotateY(state.Action.LockedYaw), new float3(0f, 0f, 1f));

            return new float3(forward.x * dodge.Speed, velocity.y, forward.z * dodge.Speed);
        }
    }
}
