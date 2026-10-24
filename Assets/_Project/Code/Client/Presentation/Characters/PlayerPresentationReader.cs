using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.Net.Prediction;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <remarks>
    /// The only place where presentation chooses between the owner's predicted data and replicated data.
    /// Both live in the same entity; only look and the action start tick differ.
    /// </remarks>
    public sealed class PlayerPresentationReader
    {
        private const uint NO_NETWORK_ID = 0u;
        private const uint NO_TICK = 0u;
        private const ushort NO_WEAPON = 0;

        private readonly IPlayerEntitySource _source;
        private readonly CombatCatalog _catalog;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatModeRules _combatModeRules;
        private readonly PlayerEntityStateCopier _playerEntityStateCopier;

        public PlayerPresentationReader(IPlayerEntitySource source, CombatCatalog catalog,
            CharacterCapabilityRules characterCapabilityRulesDependency,
            CombatActionStateMachine combatActionStateMachineDependency,
            CombatModeRules combatModeRulesDependency,
            PlayerEntityStateCopier playerEntityStateCopierDependency
        )
        {
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _combatActionStateMachine = combatActionStateMachineDependency;
            _combatModeRules = combatModeRulesDependency;
            _playerEntityStateCopier = playerEntityStateCopierDependency;
            _source = source;
            _catalog = catalog;
        }

        public GameEntity Entity
        {
            get
            {
                GameEntity entity = _source?.Entity;

                return entity != null && entity.isEnabled ? entity : null;
            }
        }

        public bool HasEntity => Entity != null;

        public bool IsReady
        {
            get
            {
                GameEntity entity = Entity;
                bool hasShape = entity != null && entity.hasCapsuleShape;
                bool hasAppearance = entity != null && entity.hasAppearance && entity.appearance.Value.HasAllMainParts();

                return hasShape && hasAppearance;
            }
        }

        public bool IsOwner => Entity?.isLocalPlayer ?? false;

        public uint NetworkId
        {
            get
            {
                GameEntity entity = Entity;

                return entity != null && entity.hasNetworkId ? entity.networkId.Value : NO_NETWORK_ID;
            }
        }

        public MovementBody Shape
        {
            get
            {
                GameEntity entity = Entity;

                if (entity == null || entity.hasCapsuleShape == false)
                    return default(MovementBody);

                return new MovementBody
                {
                    Radius = entity.capsuleShape.Radius,
                    Height = entity.capsuleShape.Height
                };
            }
        }

        public AppearanceSet Appearance
        {
            get
            {
                GameEntity entity = Entity;

                return entity != null && entity.hasAppearance ? entity.appearance.Value : default(AppearanceSet);
            }
        }

        public ClimbState Climb
        {
            get
            {
                GameEntity entity = Entity;

                return entity != null && entity.hasClimb ? entity.climb.Value : default(ClimbState);
            }
        }

        public GlideState Glide
        {
            get
            {
                GameEntity entity = Entity;

                return entity != null && entity.hasGlide ? entity.glide.Value : default(GlideState);
            }
        }

        public bool IsGrounded => Entity?.isGrounded ?? false;

        public bool IsSwimming => Entity?.isSwimming ?? false;

        public float3 StepUpDirection
        {
            get
            {
                GameEntity entity = Entity;

                return entity != null && entity.hasSteppingUp ? entity.steppingUp.Direction : float3.zero;
            }
        }

        public uint CombatModeUntilTick
        {
            get
            {
                GameEntity entity = Entity;

                return entity != null && entity.hasCombatModeUntilTick ? entity.combatModeUntilTick.Value : NO_TICK;
            }
        }

        public ushort EquippedWeaponId
        {
            get
            {
                GameEntity entity = Entity;

                return entity != null && entity.hasEquippedWeaponId ? entity.equippedWeaponId.Value : NO_WEAPON;
            }
        }

        public CombatActionState ActionState
        {
            get
            {
                GameEntity entity = Entity;

                return entity != null && entity.hasCombatActionState
                    ? entity.combatActionState.Value
                    : _combatActionStateMachine.Idle;
            }
        }

        public float DodgeYaw => ActionState.LockedYaw;

        public AbilitySlots Abilities
        {
            get
            {
                GameEntity entity = Entity;
                bool hasLoadout = _catalog != null && entity != null && entity.hasAbilityLoadout;

                if (hasLoadout == false)
                    return default(AbilitySlots);

                AbilityLoadoutComponent loadout = entity.abilityLoadout;

                return new AbilitySlots(
                    _catalog.Definitions,
                    loadout.AbilityOneId,
                    loadout.AbilityTwoId,
                    loadout.AbilityThreeId
                );
            }
        }

        public float2 Look
        {
            get
            {
                if (TryGetFreshInput(out InputCommand input))
                    return new float2(input.Yaw, input.Pitch);

                GameEntity entity = Entity;

                return entity != null && entity.hasLook ? entity.look.Value : float2.zero;
            }
        }

        public bool CanPerformCombatActions
        {
            get
            {
                GameEntity entity = Entity;

                if (entity == null)
                    return false;

                CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(
                    entity.isDead,
                    ActionState,
                    Climb,
                    entity.isSwimming,
                    Glide.IsOpen
                );

                return capabilities.CanPerformCombatActions;
            }
        }

        private bool HasOwnerPredictedState
        {
            get
            {
                GameEntity entity = Entity;

                return entity != null && entity.isLocalPlayer && entity.isPredictedMovement;
            }
        }

        public bool IsInCombatMode(uint tick)
        {
            return _combatModeRules.IsActive(CombatModeUntilTick, tick);
        }

        public bool IsDodging(uint tick)
        {
            CombatActionState action = ActionState;

            return action.ActionId == (ushort)CombatActionId.Dodge && tick < action.PhaseEndsAtTick;
        }

        public bool TryGetVisibleAction(out VisibleCombatAction action)
        {
            CombatActionState state = ActionState;

            if (HasOwnerPredictedState)
            {
                action = new VisibleCombatAction(
                    state.ActionId,
                    state.ComboIndex,
                    state.ActionInstanceId,
                    state.ActionStartedAtTick,
                    true,
                    state.PhaseIndex,
                    state.PhaseStartedAtTick,
                    state.PhaseEndsAtTick
                );

                return state.ActionId != (ushort)CombatActionId.None;
            }

            action = new VisibleCombatAction(
                state.ActionId,
                state.ComboIndex,
                state.ActionInstanceId,
                NO_TICK,
                false,
                state.PhaseIndex
            );

            return state.ActionId != (ushort)CombatActionId.None;
        }

        public bool TryGetFreshInput(out InputCommand input)
        {
            GameEntity entity = Entity;
            bool hasFreshInput = entity != null && entity.isPredictedMovement && entity.hasInput;
            input = hasFreshInput ? entity.input.Value : default(InputCommand);

            return hasFreshInput;
        }

        public bool TryGetCombatAction(out ushort actionId, out byte phaseIndex, out byte comboIndex, out float lockedYaw)
        {
            GameEntity entity = Entity;
            bool hasAction = entity != null && entity.hasCombatActionState;
            CombatActionState action = hasAction ? entity.combatActionState.Value : default(CombatActionState);

            actionId = action.ActionId;
            phaseIndex = action.PhaseIndex;
            comboIndex = action.ComboIndex;
            lockedYaw = action.LockedYaw;

            return hasAction;
        }

        public bool TryGetSimulationState(out PlayerSimulationState state)
        {
            GameEntity entity = Entity;
            bool isPredicted = entity != null && entity.isPredictedMovement;
            state = isPredicted ? _playerEntityStateCopier.Read(entity) : default(PlayerSimulationState);

            return isPredicted;
        }
    }
}
