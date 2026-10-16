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
    /// <summary>Возит компоненты, помеченные <c>[Replicated]</c>, из серверной сущности в зеркала клиентов.</summary>
    /// <remarks>
    /// Номер сущности едет полем, а не пакетом: он нужен зеркалу с первого кадра и обязан прийти
    /// вместе со спавном.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class EntityReplicator : NetworkBehaviour
    {
        private readonly SyncVar<uint> _networkId = new SyncVar<uint>();
        private readonly ReplicationWriter _packet = new ReplicationWriter();
        private readonly List<byte[]> _packetsBeforeMirror = new List<byte[]>();

        private ReplicatedComponentCatalog _catalog;
        private ReplicatedEntityTracker _tracker;
        private GameEntity _entity;

        /// <summary>Ноль, пока номер не приехал.</summary>
        public uint NetworkId => _networkId.Value;

        /// <remarks>
        /// Зовёт фабрика до спавна, последним шагом сборки: состояние на этот момент получат первые зрители,
        /// дальнейшие правки уедут отличиями.
        /// </remarks>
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
            SyncedFieldWriter.WriteNetworkIdIfLinked(_entity, _networkId.Value);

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

        /// <remarks>FishNet зовёт это для каждого, кому объект только что показан: и при спавне, и когда зритель подошёл позже.</remarks>
        public override void OnSpawnServer(NetworkConnection connection)
        {
            base.OnSpawnServer(connection);

            bool isRemoteViewer = _tracker != null && connection.IsLocalClient == false;

            if (isRemoteViewer == false)
                return;

            _packet.Clear();
            _tracker.WriteEverything(_packet);
            ReceiveEverything(connection, _packet.Written);
        }

        private void Awake()
        {
            _catalog = ReplicatedComponentCatalog.Game;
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
                ReceiveChanges(_packet.Written);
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

        /// <remarks>Пакет живёт в буфере чтения FishNet только на время вызова, поэтому до зеркала хранится копия.</remarks>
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

        /// <remarks>У своего персонажа часть компонентов ведёт предсказание — их правит сверка, а не пакет.</remarks>
        private void Apply(ArraySegment<byte> packet)
        {
            IReadOnlyList<int> skipped = IsOwner
                ? OwnerPredictedComponents.Indices
                : ReplicatedChangeApplier.NothingSkipped;

            ReplicatedChangeApplier.Apply(packet, _entity, _catalog, skipped);
        }

        private void OnNetworkIdChanged(uint previous, uint next, bool asServer)
        {
            SyncedFieldWriter.WriteNetworkIdIfLinked(_entity, next);
        }
    }
}
