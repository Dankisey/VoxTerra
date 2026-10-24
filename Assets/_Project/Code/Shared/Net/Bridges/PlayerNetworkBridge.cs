using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.Net.Prediction;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using FishNet.Object;
using FishNet.Object.Prediction;
using FishNet.Object.Synchronizing;
using FishNet.Transporting;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Net.Bridges
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EntityReplicator))]
    public sealed class PlayerNetworkBridge : NetworkBehaviour
    {
        public event System.Action<ProjectileVisualMessage> PredictedProjectileSpawned;

        private readonly SyncVar<MovementBody> _body = new SyncVar<MovementBody>();

        private readonly SyncVar<Vector2> _look = new SyncVar<Vector2>();

        private readonly SyncVar<AppearanceSet> _appearance = new SyncVar<AppearanceSet>();

        private readonly SyncVar<ushort> _abilityOneId = new SyncVar<ushort>();
        private readonly SyncVar<ushort> _abilityTwoId = new SyncVar<ushort>();
        private readonly SyncVar<ushort> _abilityThreeId = new SyncVar<ushort>();

        private readonly PredictedProjectileBuilder _predictedProjectile = new PredictedProjectileBuilder(CombatEffectModules.Default);
        private readonly System.Collections.Generic.List<ProjectileVisualMessage> _predictedProjectileMessages = new System.Collections.Generic.List<ProjectileVisualMessage>();

        private GameEntity _entity;
        private IWorld _world;
        private MovementSettings _settings;
        private BridgeCombatContent _content = BridgeCombatContent.Unlinked;
        private EntityAimTargetFilter _aimTargets;
        private IPlayerInputSource _inputSource;
        private LastKnownInput _lastKnownInput;

        public uint CombatModeUntilTick => HasLiveEntity && _entity.hasCombatModeUntilTick
            ? _entity.combatModeUntilTick.Value
            : 0u;

        public ushort EquippedWeaponId => HasLiveEntity && _entity.hasEquippedWeaponId
            ? _entity.equippedWeaponId.Value
            : (ushort)0;

        public bool NeedsOwnSmoothing => IsServerStarted && IsOwner == false;

        public float DodgeYaw => HasLiveEntity && _entity.hasCombatActionState
            ? _entity.combatActionState.Value.LockedYaw
            : 0f;

        public CombatActionPhase VisibleActionPhase => (CombatActionPhase)VisibleActionState.PhaseIndex;

        public CombatActionState ActionState => VisibleActionState;

        public ClimbState Climb => HasLiveEntity && _entity.hasClimb
            ? _entity.climb.Value
            : default(ClimbState);

        public GlideState Glide => HasLiveEntity && _entity.hasGlide
            ? _entity.glide.Value
            : default(GlideState);

        public AbilitySlots Abilities => _content.AbilitiesOf(_entity);

        public uint NetworkId => HasLiveEntity && _entity.hasNetworkId
            ? _entity.networkId.Value
            : 0u;

        public float2 Look
        {
            get
            {
                if (TryGetFreshInput(out InputCommand input))
                    return new float2(input.Yaw, input.Pitch);

                return new float2(_look.Value.x, _look.Value.y);
            }
        }

        public bool IsGrounded => HasLiveEntity && _entity.isGrounded;

        public bool IsSwimming => HasLiveEntity && _entity.isSwimming;

        public float3 StepUpDirection => HasLiveEntity && _entity.hasSteppingUp ? _entity.steppingUp.Direction : float3.zero;

        public MovementBody Body => _body.Value;

        public AppearanceSet Appearance => _appearance.Value;

        private bool HasLiveEntity => _entity != null && _entity.isEnabled;

        private bool IsOwnerPredicted => IsOwner && HasLiveEntity && _entity.isPredictedMovement;

        private bool HasSimulationState => HasLiveEntity && _entity.isPredictedMovement;

        private bool ShouldPredictHere
        {
            get
            {
                if (HasLiveEntity == false || _entity.isPredictedMovement == false)
                    return false;

                if (_body.Value.Height <= 0f)
                    return false;

                return IsServerStarted || IsOwner;
            }
        }

        private CombatActionState VisibleActionState => HasLiveEntity && _entity.hasCombatActionState
            ? _entity.combatActionState.Value
            : CombatActionStateMachine.Idle;

        private AbilityLoadout SyncedLoadout => new AbilityLoadout(
            _abilityOneId.Value,
            _abilityTwoId.Value,
            _abilityThreeId.Value
        );

        public bool IsInCombatMode(uint tick)
        {
            return CombatModeRules.IsActive(CombatModeUntilTick, tick);
        }

        public bool CanPerformCombatActions
        {
            get
            {
                bool isDead = HasLiveEntity && _entity.isDead;
                bool isSwimming = HasLiveEntity && _entity.isSwimming;
                CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(isDead, VisibleActionState, Climb, isSwimming, Glide.IsOpen);

                return HasLiveEntity && capabilities.CanPerformCombatActions;
            }
        }

        public bool IsDodging(uint tick)
        {
            bool hasAction = HasLiveEntity && _entity.hasCombatActionState;

            if (hasAction == false)
                return false;

            CombatActionState action = _entity.combatActionState.Value;

            return action.ActionId == (ushort)CombatActionId.Dodge && tick < action.PhaseEndsAtTick;
        }

        public bool TryGetVisibleAction(out VisibleCombatAction action)
        {
            if (IsOwnerPredicted && _entity.hasCombatActionState)
            {
                CombatActionState state = _entity.combatActionState.Value;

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

            CombatActionState visible = VisibleActionState;

            action = new VisibleCombatAction(
                visible.ActionId,
                visible.ComboIndex,
                visible.ActionInstanceId,
                0u,
                false,
                visible.PhaseIndex
            );

            return visible.ActionId != (ushort)CombatActionId.None;
        }

        public bool TryGetFreshInput(out InputCommand input)
        {
            bool hasFreshInput = HasLiveEntity && _entity.isPredictedMovement && _entity.hasInput;
            input = hasFreshInput ? _entity.input.Value : default(InputCommand);

            return hasFreshInput;
        }

        public bool TryGetCombatAction(out ushort actionId, out byte phaseIndex, out byte comboIndex, out float lockedYaw)
        {
            actionId = 0;
            phaseIndex = 0;
            comboIndex = 0;
            lockedYaw = 0f;

            bool hasAction = HasLiveEntity && _entity.hasCombatActionState;

            if (hasAction == false)
                return false;

            CombatActionState action = _entity.combatActionState.Value;
            actionId = action.ActionId;
            phaseIndex = action.PhaseIndex;
            comboIndex = action.ComboIndex;
            lockedYaw = action.LockedYaw;

            return true;
        }

        public bool TryGetSimulationState(out PlayerSimulationState state)
        {
            state = default(PlayerSimulationState);

            if (HasSimulationState == false)
                return false;

            state = PlayerEntityStateCopier.Read(_entity);

            return true;
        }

        public void LinkEntity(
            GameEntity entity,
            GameContext game,
            IWorld world,
            MovementSettings settings,
            CombatCatalog catalog
        )
        {
            _entity = entity;
            _world = world;
            _settings = settings;
            _content = new BridgeCombatContent(catalog);
            _aimTargets = new EntityAimTargetFilter(game, entity);

            SyncedFieldWriter.WriteBodyIfArrived(_entity, _body.Value);
            SyncedFieldWriter.WriteAbilityLoadoutIfLinked(_entity, SyncedLoadout);
            BecomePredictedIfOwnMirror();
        }

        public void SetInputSource(IPlayerInputSource inputSource)
        {
            _inputSource = inputSource;
        }

        public void WriteAbilityLoadout(AbilityLoadout loadout)
        {
            _abilityOneId.Value = loadout.FirstId;
            _abilityTwoId.Value = loadout.SecondId;
            _abilityThreeId.Value = loadout.ThirdId;

            SyncedFieldWriter.WriteAbilityLoadoutIfLinked(_entity, SyncedLoadout);
        }

        public void WriteBody(MovementBody body)
        {
            _body.Value = body;
            SyncedFieldWriter.WriteBodyIfArrived(_entity, body);
        }

        public void WriteAppearance(AppearanceSet appearance)
        {
            _appearance.Value = appearance;
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();

            TimeManager.OnTick += OnTick;
            TimeManager.OnPostTick += OnPostTick;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();

            BecomePredictedIfOwnMirror();
        }

        public override void OnStopNetwork()
        {
            TimeManager.OnTick -= OnTick;
            TimeManager.OnPostTick -= OnPostTick;

            base.OnStopNetwork();
        }

        public override void CreateReconcile()
        {
            if (IsServerStarted == false || ShouldPredictHere == false)
                return;

            PlayerSimulationState state = PlayerEntityStateCopier.Read(_entity);
            PlayerReconcileSnapshot snapshot = new PlayerReconcileSnapshot(TimeManager.LocalTick, state);

            Reconcile(snapshot);
        }

        private void Awake()
        {
            _body.OnChange += OnBodyChanged;
            _abilityOneId.OnChange += OnAbilitySlotChanged;
            _abilityTwoId.OnChange += OnAbilitySlotChanged;
            _abilityThreeId.OnChange += OnAbilitySlotChanged;
        }

        private void OnDestroy()
        {
            _body.OnChange -= OnBodyChanged;
            _abilityOneId.OnChange -= OnAbilitySlotChanged;
            _abilityTwoId.OnChange -= OnAbilitySlotChanged;
            _abilityThreeId.OnChange -= OnAbilitySlotChanged;
        }

        [Replicate]
        private void Move(InputCommand input, ReplicateState state = ReplicateState.Invalid, Channel channel = Channel.Unreliable)
        {
            if (ShouldPredictHere == false)
                return;

            input = WithKnownLook(input, state);

            _entity.ReplaceInput(input);

            PlayerSimulationState current = PlayerEntityStateCopier.Read(_entity);
            PlayerCombatContent combatContent = _content.CreatePlayerContent(_entity, _aimTargets);

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                current,
                input,
                _body.Value,
                _world,
                _settings,
                combatContent
            );

            PlayerEntityStateCopier.Write(_entity, result);
            WriteTransform(result.Movement.Position, result.Movement.Rotation);
            bool isOwnerFirstRun = IsClientStarted && IsOwner && state.ContainsReplayed() == false;
            bool isServerCommand = IsServerStarted && state.ContainsCreated();

            if (isOwnerFirstRun && HasLiveEntity)
                PublishPredictedProjectiles(result, input);

            if (isServerCommand)
                WriteLookForViewers(input);
        }

        [Reconcile]
        private void Reconcile(PlayerReconcileSnapshot snapshot, Channel channel = Channel.Unreliable)
        {
            if (ShouldPredictHere == false)
                return;

            PlayerSimulationState state = snapshot.ToState();

            PlayerEntityStateCopier.Write(_entity, state);

            WriteTransform(state.Movement.Position, state.Movement.Rotation);
        }

        private void OnTick()
        {
            Move(ReadInput());
        }

        private void OnPostTick()
        {
            CreateReconcile();
        }

        private InputCommand ReadInput()
        {
            if (IsOwner == false || _inputSource == null)
                return default(InputCommand);

            InputCommand command = _inputSource.ReadCommand(TimeManager.LocalTick);
            command.ClaimedTick = TimeManager.LocalTickToTick(command.Tick);

            return command;
        }

        private InputCommand WithKnownLook(InputCommand input, ReplicateState state)
        {
            if (state.ContainsCreated())
            {
                _lastKnownInput.Remember(input);

                return input;
            }

            return _lastKnownInput.Filled(input);
        }

        private void WriteLookForViewers(InputCommand input)
        {
            _look.Value = new Vector2(input.Yaw, input.Pitch);
        }

        private void PublishPredictedProjectiles(PlayerSimulationState result, InputCommand input)
        {
            _predictedProjectile.Build(
                result,
                input,
                _world,
                _content,
                _body.Value,
                _content.AbilitiesOf(_entity),
                NetworkId,
                _predictedProjectileMessages
            );

            foreach (ProjectileVisualMessage message in _predictedProjectileMessages)
                PredictedProjectileSpawned?.Invoke(message);
        }

        private void WriteTransform(float3 position, quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
        }

        private void BecomePredictedIfOwnMirror()
        {
            bool isUnpredictedOwnMirror = HasLiveEntity
                && IsOwner
                && IsServerStarted == false
                && _entity.isPredictedMovement == false;

            if (isUnpredictedOwnMirror == false)
                return;

            PredictedEntityCompleter.Complete(_entity, transform, _content, _body.Value, SyncedLoadout);
        }

        private void OnBodyChanged(MovementBody previous, MovementBody next, bool asServer)
        {
            SyncedFieldWriter.WriteBodyIfArrived(_entity, next);
        }

        private void OnAbilitySlotChanged(ushort previous, ushort next, bool asServer)
        {
            SyncedFieldWriter.WriteAbilityLoadoutIfLinked(_entity, SyncedLoadout);
        }
    }
}
