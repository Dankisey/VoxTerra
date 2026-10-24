using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.Net.Prediction;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using FishNet.Object;
using FishNet.Object.Prediction;
using FishNet.Transporting;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Shared.Net.Bridges
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EntityReplicator))]
    public sealed class PlayerNetworkBridge : NetworkBehaviour
    {
        private ProjectileFall _projectileFall;
        private MovementStep _movementStep;
        private AbilityRules _abilityRules;
        private CombatActionStateMachine _combatActionStateMachine;
        private CombatEffectModules _combatEffectModules;
        private LivingEntityFinder _livingEntityFinder;
        private MobFactionRules _mobFactionRules;
        private MovementBodyReader _movementBodyReader;
        private PlayerEntityStateCopier _playerEntityStateCopier;
        private PlayerInteraction _playerInteraction;
        private PlayerSimulationStep _playerSimulationStep;
        private TeamRelation _teamRelation;
        private ActionTriggerClock _actionTriggerClock;
        private PlayerPlayingAction _playerPlayingAction;
        private ProjectilePredictionKey _projectilePredictionKey;
        public event System.Action<ProjectileVisualMessage> PredictedProjectileSpawned;

        private PlayerPredictionRunner _runner;
        private IPlayerInputSource _inputSource;
        [Zenject.Inject]
        public void InjectCalculators(
            AbilityRules abilityRulesDependency,
            CombatActionStateMachine combatActionStateMachineDependency,
            CombatEffectModules combatEffectModulesDependency,
            LivingEntityFinder livingEntityFinderDependency,
            MobFactionRules mobFactionRulesDependency,
            MovementBodyReader movementBodyReaderDependency,
            PlayerEntityStateCopier playerEntityStateCopierDependency,
            PlayerInteraction playerInteractionDependency,
            PlayerSimulationStep playerSimulationStepDependency,
            TeamRelation teamRelationDependency,
            ActionTriggerClock actionTriggerClock,
            PlayerPlayingAction playerPlayingAction,
            ProjectilePredictionKey projectilePredictionKey,
            ProjectileFall projectileFall,
            MovementStep movementStep
        )
        {
            _projectileFall = projectileFall;
            _movementStep = movementStep;
            _abilityRules = abilityRulesDependency;
            _combatActionStateMachine = combatActionStateMachineDependency;
            _combatEffectModules = combatEffectModulesDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _mobFactionRules = mobFactionRulesDependency;
            _movementBodyReader = movementBodyReaderDependency;
            _playerEntityStateCopier = playerEntityStateCopierDependency;
            _playerInteraction = playerInteractionDependency;
            _playerSimulationStep = playerSimulationStepDependency;
            _teamRelation = teamRelationDependency;
            _actionTriggerClock = actionTriggerClock;
            _playerPlayingAction = playerPlayingAction;
            _projectilePredictionKey = projectilePredictionKey;
        }

        public bool NeedsOwnSmoothing => IsServerStarted && IsOwner == false;

        private bool CanSimulateHere
        {
            get
            {
                bool canStep = _runner != null && _runner.CanStep;

                return canStep && (IsServerStarted || IsOwner);
            }
        }

        private bool IsOwnClientMirror => IsOwner && IsServerStarted == false;

        public void LinkEntity(
            GameEntity entity,
            GameContext game,
            IWorld world,
            MovementSettings settings,
            CombatCatalog catalog
        )
        {
            PredictedProjectileBuilder predictedProjectile = new PredictedProjectileBuilder(
                _combatEffectModules,
                _actionTriggerClock,
                _playerPlayingAction,
                _projectilePredictionKey,
                projectileFall: _projectileFall
            );
            _runner = new PlayerPredictionRunner(entity, game, world, settings, catalog,
                abilityRulesDependency: _abilityRules,
                combatActionStateMachineDependency: _combatActionStateMachine,
                livingEntityFinderDependency: _livingEntityFinder,
                mobFactionRulesDependency: _mobFactionRules,
                movementBodyReaderDependency: _movementBodyReader,
                playerEntityStateCopierDependency: _playerEntityStateCopier,
                playerInteractionDependency: _playerInteraction,
                playerSimulationStepDependency: _playerSimulationStep,
                teamRelationDependency: _teamRelation,
                predictedProjectile: predictedProjectile,
                movementStep: _movementStep
            );

            CompleteOwnMirrorIfReady();
            MarkLocalPlayerIfOwned();
        }

        public void SetInputSource(IPlayerInputSource inputSource)
        {
            _inputSource = inputSource;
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

            CompleteOwnMirrorIfReady();
            MarkLocalPlayerIfOwned();
        }

        public override void OnStopNetwork()
        {
            TimeManager.OnTick -= OnTick;
            TimeManager.OnPostTick -= OnPostTick;

            base.OnStopNetwork();
        }

        public override void CreateReconcile()
        {
            if (IsServerStarted == false || CanSimulateHere == false)
                return;

            PlayerReconcileSnapshot snapshot = new PlayerReconcileSnapshot(TimeManager.LocalTick, _runner.State);

            Reconcile(snapshot);
        }

        [Replicate]
        private void Move(InputCommand input, ReplicateState state = ReplicateState.Invalid, Channel channel = Channel.Unreliable)
        {
            if (CanSimulateHere == false)
                return;

            input = _runner.WithKnownLook(input, state.ContainsCreated());

            PlayerSimulationState result = _runner.Step(input);

            WriteTransform(result.Movement.Position, result.Movement.Rotation);
            bool isOwnerFirstRun = IsClientStarted && IsOwner && state.ContainsReplayed() == false;
            bool isServerCommand = IsServerStarted && state.ContainsCreated();

            if (isOwnerFirstRun)
                PublishPredictedProjectiles(result, input);

            if (isServerCommand)
                _runner.WriteLookForViewers(input);
        }

        [Reconcile]
        private void Reconcile(PlayerReconcileSnapshot snapshot, Channel channel = Channel.Unreliable)
        {
            if (CanSimulateHere == false)
                return;

            PlayerSimulationState state = snapshot.State;

            _runner.Restore(state);

            WriteTransform(state.Movement.Position, state.Movement.Rotation);
        }

        private void OnTick()
        {
            CompleteOwnMirrorIfReady();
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

        private void PublishPredictedProjectiles(PlayerSimulationState result, InputCommand input)
        {
            foreach (ProjectileVisualMessage message in _runner.PredictProjectiles(result, input))
                PredictedProjectileSpawned?.Invoke(message);
        }

        private void WriteTransform(float3 position, quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
        }

        // Mirror components arrive by replication in any order relative to linking and client start.
        private void CompleteOwnMirrorIfReady()
        {
            if (_runner == null || IsOwnClientMirror == false)
                return;

            _runner.CompleteOwnMirrorIfReady(transform.position, transform.rotation);
        }

        private void MarkLocalPlayerIfOwned()
        {
            if (_runner != null && IsOwner)
                _runner.MarkLocalPlayer();
        }
    }
}
