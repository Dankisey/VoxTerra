using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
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
        /// <summary>Для вызовов, которым боевой каталог не передали.</summary>
        public const uint INPUT_BUFFER_TICKS = (uint)CombatCatalogData.DEFAULT_INPUT_BUFFER_TICKS;

        public static PlayerSimulationState AcceptInput(PlayerSimulationState state, InputCommand input)
        {
            return AcceptInput(state, input, INPUT_BUFFER_TICKS);
        }

        /// <remarks>Без оружия не знает, какое действие идёт, поэтому удержание здесь связку не продолжает.</remarks>
        public static PlayerSimulationState AcceptInput(PlayerSimulationState state, InputCommand input, uint bufferTicks)
        {
            return PlayerInputBufferFiller.Fill(state, input, bufferTicks, null);
        }

        /// <remarks>Правила удержания читаются у действия, которое идёт сейчас: его находят по оружию и слотам.</remarks>
        public static PlayerSimulationState AcceptInput(
            PlayerSimulationState state,
            InputCommand input,
            uint bufferTicks,
            MeleeWeaponDefinition katana,
            BowWeaponDefinition bow = null,
            AbilitySlots abilities = default(AbilitySlots)
        )
        {
            CombatActionDefinition playingAction = PlayerPlayingAction.Of(state.Action, katana, bow, abilities);

            return PlayerInputBufferFiller.Fill(state, input, bufferTicks, playingAction);
        }

        /// <summary>Меняет два стартовых оружия только в нейтральном состоянии.</summary>
        public static PlayerSimulationState TrySwitchWeapon(PlayerSimulationState state, InputCommand input)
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

        public static PlayerSimulationState TryStartBufferedAction(PlayerSimulationState state, InputCommand input, DodgeDefinition dodge)
        {
            return TryStartBufferedAction(state, input, dodge, null);
        }

        public static PlayerSimulationState TryStartBufferedAction(
            PlayerSimulationState state,
            InputCommand input,
            DodgeDefinition dodge,
            MeleeWeaponDefinition katana
        )
        {
            return TryStartBufferedAction(state, input, dodge, katana, null);
        }

        public static PlayerSimulationState TryStartBufferedAction(
            PlayerSimulationState state,
            InputCommand input,
            DodgeDefinition dodge,
            MeleeWeaponDefinition katana,
            BowWeaponDefinition bow,
            AbilitySlots abilities = default(AbilitySlots),
            IAimTargetFilter aimTargets = null
        )
        {
            return PlayerActionStarter.TryStart(state, input, dodge, katana, bow, abilities, aimTargets);
        }

        public static PlayerSimulationState Advance(PlayerSimulationState state, uint tick, DodgeDefinition dodge)
        {
            return Advance(state, tick, dodge, null);
        }

        public static PlayerSimulationState Advance(PlayerSimulationState state, uint tick, DodgeDefinition dodge, MeleeWeaponDefinition katana)
        {
            return Advance(state, default(InputCommand), tick, dodge, katana, null);
        }

        public static PlayerSimulationState Advance(
            PlayerSimulationState state,
            InputCommand input,
            uint tick,
            DodgeDefinition dodge,
            MeleeWeaponDefinition katana,
            BowWeaponDefinition bow,
            AbilitySlots abilities = default(AbilitySlots)
        )
        {
            return PlayerActionAdvancer.Advance(state, input, tick, dodge, katana, bow, abilities);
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
