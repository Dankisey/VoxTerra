using System;
using System.Collections.Generic;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Prediction;
using _Project.Code.Shared.Net.Replication;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using FishNet.Transporting;
using UnityEngine;

namespace _Project.Code.Shared.Net.Replication
{
    [DisallowMultipleComponent]
    public sealed class EntityReplicator : NetworkBehaviour
    {
        private readonly SyncVar<uint> _networkId = new SyncVar<uint>();
        private readonly ReplicationWriter _packet = new ReplicationWriter();
        private readonly List<byte[]> _packetsBeforeMirror = new List<byte[]>();

        private ReplicatedComponentCatalog _catalog;
        private ReplicatedEntityTracker _tracker;
        private GameEntity _entity;
        private OwnerPredictedComponents _ownerPredictedComponents;
        private ReplicatedChangeApplier _replicatedChangeApplier;
        private SyncedFieldWriter _syncedFieldWriter;
        [Zenject.Inject]
        public void InjectCalculators(
            OwnerPredictedComponents ownerPredictedComponentsDependency,
            ReplicatedChangeApplier replicatedChangeApplierDependency,
            SyncedFieldWriter syncedFieldWriterDependency,
            ReplicatedComponentCatalog catalog
        )
        {
            _catalog = catalog;
            _ownerPredictedComponents = ownerPredictedComponentsDependency;
            _replicatedChangeApplier = replicatedChangeApplierDependency;
            _syncedFieldWriter = syncedFieldWriterDependency;
        }

        public uint NetworkId => _networkId.Value;

        public void TrackServerEntity(GameEntity entity)
        {
            _entity = entity;
            _networkId.Value = entity.networkId.Value;
            _tracker = new ReplicatedEntityTracker(_catalog);
            _tracker.Track(entity);
        }

        public void LinkMirror(GameEntity mirror)
        {
            _entity = mirror;
            _syncedFieldWriter.WriteNetworkIdIfLinked(_entity, _networkId.Value);

            foreach (byte[] packet in _packetsBeforeMirror)
                Apply(new ArraySegment<byte>(packet));

            _packetsBeforeMirror.Clear();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();

            TimeManager.OnPostTick += SendChanges;
        }

        public override void OnStopServer()
        {
            TimeManager.OnPostTick -= SendChanges;
            _tracker?.Stop();

            base.OnStopServer();
        }

        public override void OnSpawnServer(NetworkConnection connection)
        {
            base.OnSpawnServer(connection);

            bool isRemoteViewer = _tracker != null && connection.IsLocalClient == false;

            if (isRemoteViewer == false)
                return;

            _packet.Clear();
            _tracker.WriteEverything(_packet);
            ReceiveEverything(connection, _packet.WrittenBytes);
        }

        private void Awake()
        {
            _networkId.OnChange += OnNetworkIdChanged;
        }

        private void OnDestroy()
        {
            _networkId.OnChange -= OnNetworkIdChanged;
        }

        private void SendChanges()
        {
            _packet.Clear();

            if (_tracker != null && _tracker.TryWriteChanges(_packet))
                ReceiveChanges(_packet.WrittenBytes);
        }

        [ObserversRpc(ExcludeServer = true)]
        private void ReceiveChanges(ArraySegment<byte> packet, Channel channel = Channel.Reliable)
        {
            ApplyOrKeep(packet);
        }

        [TargetRpc(ExcludeServer = true)]
        private void ReceiveEverything(NetworkConnection connection, ArraySegment<byte> packet, Channel channel = Channel.Reliable)
        {
            ApplyOrKeep(packet);
        }

        private void ApplyOrKeep(ArraySegment<byte> packet)
        {
            bool hasMirror = _entity != null && _entity.isEnabled;

            if (hasMirror)
            {
                Apply(packet);

                return;
            }

            byte[] copy = new byte[packet.Count];
            Buffer.BlockCopy(packet.Array, packet.Offset, copy, 0, packet.Count);
            _packetsBeforeMirror.Add(copy);
        }

        private void Apply(ArraySegment<byte> packet)
        {
            IReadOnlyList<int> skipped = IsOwner
                ? _ownerPredictedComponents.Indices
                : _replicatedChangeApplier.NothingSkipped;
            _replicatedChangeApplier.Apply(packet, _entity, _catalog, skipped);
        }

        private void OnNetworkIdChanged(uint previous, uint next, bool asServer)
        {
            if (_entity == null)
                return;

            _syncedFieldWriter.WriteNetworkIdIfLinked(_entity, next);
        }
    }
}
