using System;
using System.Collections.Generic;
using _Project.Code.Shared.Net.Replication;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using FishNet.Transporting;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>Возит компоненты, помеченные <c>[Replicated]</c>, из серверной сущности в зеркала клиентов.</summary>
    /// <remarks>
    /// Обособлен: системы и отображение о нём не знают и его не зовут — он сам раз в тик, после
    /// симуляции, собирает изменившиеся компоненты и шлёт их зрителям одним пакетом, а у клиента
    /// кладёт их в компоненты зеркала. Новому компоненту достаточно атрибута, новому существу —
    /// этого компонента на префабе. Новый зритель получает всё, что знают остальные, отдельным
    /// пакетом сразу после спавна у себя. На хосте зеркало — сама серверная сущность, и копировать
    /// нечего: пакеты хосту не идут.
    ///
    /// Номер сущности едет полем, а не пакетом: он нужен зеркалу с первого кадра и обязан прийти
    /// вместе со спавном. Выдаёт его только сервер — <c>ObjectId</c> FishNet другое пространство номеров.
    /// Zenject в объекты FishNet не внедряет, поэтому сущность компонент получает от фабрики
    /// (сервер) или от зеркала сущностей (клиент).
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

        /// <summary>Идентификатор сущности, выданный сервером. Ноль до того, как он приехал.</summary>
        public uint NetworkId => _networkId.Value;

        /// <summary>Начинает возить серверную сущность. Зовёт фабрика до спавна, последним шагом сборки.</summary>
        /// <remarks>Состояние на этот момент станет тем, что получат первые зрители; дальнейшие правки уедут отличиями.</remarks>
        public void TrackServerEntity(GameEntity entity)
        {
            _entity = entity;
            _networkId.Value = entity.networkId.Value;
            _tracker = new ReplicatedEntityTracker(_catalog);
            _tracker.Track(entity);
        }

        /// <summary>Связывает объект с зеркалом клиента и отдаёт ему всё, что пришло раньше.</summary>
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

        /// <remarks>После тика, когда симуляция уже всё посчитала.</remarks>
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
