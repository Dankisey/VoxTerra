using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    public sealed class PlayerCombatActions
    {
        public const uint INPUT_BUFFER_TICKS = (uint)CombatCatalogData.DEFAULT_INPUT_BUFFER_TICKS;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly PlayerActionAdvancer _playerActionAdvancer;
        private readonly PlayerActionStarter _playerActionStarter;
        private readonly PlayerInputBufferFiller _playerInputBufferFiller;
        private readonly PlayerPlayingAction _playerPlayingAction;

        public PlayerCombatActions(
            CharacterCapabilityRules characterCapabilityRulesDependency,
            PlayerActionAdvancer playerActionAdvancerDependency,
            PlayerActionStarter playerActionStarterDependency,
            PlayerInputBufferFiller playerInputBufferFillerDependency,
            PlayerPlayingAction playerPlayingActionDependency
        )
        {
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _playerActionAdvancer = playerActionAdvancerDependency;
            _playerActionStarter = playerActionStarterDependency;
            _playerInputBufferFiller = playerInputBufferFillerDependency;
            _playerPlayingAction = playerPlayingActionDependency;
        }

        public PlayerSimulationState AcceptInput(
            PlayerSimulationState state,
            InputCommand input,
            PlayerCombatContent combatContent
        )
        {
            CombatActionDefinition playingAction = _playerPlayingAction.Of(state.Combat.Action, combatContent.Katana, combatContent.Bow, combatContent.Abilities);

            return _playerInputBufferFiller.Fill(state, input, combatContent.InputBufferTicks, playingAction);
        }

        public PlayerSimulationState SwitchWeaponIfPressedAtRest(PlayerSimulationState state, InputCommand input)
        {
            bool wantsSwitch = (input.PressedButtons & PlayerInputButtons.SwitchWeapon) != PlayerInputButtons.None;
            bool isNeutral = state.Combat.Action.ActionId == (ushort)CombatActionId.None;
            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(state.Health.IsDead, state.Combat.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            bool canSwitch = wantsSwitch && isNeutral && capabilities.CanPerformCombatActions;

            if (canSwitch == false)
                return state;

            bool holdsKatana = state.Combat.EquippedWeaponId == (ushort)CombatActionId.Katana;
            state.Combat.EquippedWeaponId = holdsKatana ? (ushort)CombatActionId.Bow : (ushort)CombatActionId.Katana;

            return state;
        }

        public bool TryStartBufferedAction(
            ref PlayerSimulationState state,
            InputCommand input,
            PlayerCombatContent combatContent
        )
        {
            return _playerActionStarter.TryStart(ref state, input, combatContent);
        }

        public PlayerSimulationState Advance(
            PlayerSimulationState state,
            InputCommand input,
            uint tick,
            PlayerCombatContent combatContent
        )
        {
            return _playerActionAdvancer.Advance(state, input, tick, combatContent);
        }

        public float3 HorizontalVelocity(PlayerSimulationState state, float3 velocity, uint tick, DodgeDefinition dodge)
        {
            bool isDodging = state.Combat.Action.ActionId == (ushort)CombatActionId.Dodge && tick < state.Combat.Action.PhaseEndsAtTick;

            if (isDodging == false)
                return velocity;

            float3 forward = math.mul(quaternion.RotateY(state.Combat.Action.LockedYaw), new float3(0f, 0f, 1f));

            return new float3(forward.x * dodge.Speed, velocity.y, forward.z * dodge.Speed);
        }
    }
}
