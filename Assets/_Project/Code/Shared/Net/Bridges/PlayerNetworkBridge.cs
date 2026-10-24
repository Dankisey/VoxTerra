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

namespace _Project.Code.Shared.Net.Bridges
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EntityReplicator))]
    public sealed class PlayerNetworkBridge : NetworkBehaviour
    {
        public event System.Action<ProjectileVisualMessage> PredictedProjectileSpawned;

        private PlayerPredictionRunner _runner;
        private IPlayerInputSource _inputSource;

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
            _runner = new PlayerPredictionRunner(entity, game, world, settings, catalog);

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
