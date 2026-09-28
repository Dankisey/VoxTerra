using System;
using System.Collections.Generic;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using FishNet.Object;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Следит за мостами заспавненных игроков и отдаёт каждый на подписку и отписку.</summary>
    /// <remarks>
    /// Вложен в сервисы отображения, а не стал их базовым классом: в предка потом полезла бы
    /// чужая логика.
    /// </remarks>
    public sealed class SpawnedBridgeTracker
    {
        private readonly NetworkManager _network;
        private readonly Action<PlayerNetworkBridge> _subscribe;
        private readonly Action<PlayerNetworkBridge> _unsubscribe;
        private readonly Action _allRemoved;
        private readonly Dictionary<int, PlayerNetworkBridge> _bridges = new Dictionary<int, PlayerNetworkBridge>();

        public SpawnedBridgeTracker(
            NetworkManager network,
            Action<PlayerNetworkBridge> subscribe,
            Action<PlayerNetworkBridge> unsubscribe,
            Action allRemoved
        )
        {
            _network = network;
            _subscribe = subscribe;
            _unsubscribe = unsubscribe;
            _allRemoved = allRemoved;
        }

        public void Start()
        {
            _network.ClientManager.Objects.OnSpawnedAdd += OnSpawnedAdd;
            _network.ClientManager.Objects.OnSpawnedRemove += OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear += OnSpawnedClear;

            foreach (KeyValuePair<int, NetworkObject> pair in _network.ClientManager.Objects.Spawned)
                OnSpawnedAdd(pair.Key, pair.Value);
        }

        public void Stop()
        {
            _network.ClientManager.Objects.OnSpawnedAdd -= OnSpawnedAdd;
            _network.ClientManager.Objects.OnSpawnedRemove -= OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear -= OnSpawnedClear;

            ForgetAll();
        }

        private void OnSpawnedAdd(int objectId, NetworkObject networkObject)
        {
            if (networkObject == null || _bridges.ContainsKey(objectId))
                return;

            if (networkObject.TryGetComponent(out PlayerNetworkBridge bridge) == false)
                return;

            _bridges.Add(objectId, bridge);
            _subscribe(bridge);
        }

        private void OnSpawnedRemove(int objectId, NetworkObject networkObject)
        {
            if (_bridges.TryGetValue(objectId, out PlayerNetworkBridge bridge) == false)
                return;

            _unsubscribe(bridge);
            _bridges.Remove(objectId);
        }

        private void OnSpawnedClear()
        {
            ForgetAll();
            _allRemoved();
        }

        private void ForgetAll()
        {
            foreach (PlayerNetworkBridge bridge in _bridges.Values)
                _unsubscribe(bridge);

            _bridges.Clear();
        }
    }
}
