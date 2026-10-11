using System;
using System.Collections.Generic;
using FishNet.Managing;
using FishNet.Object;

namespace _Project.Code.Client.Net
{
    /// <summary>Держит свой объект на каждый подходящий сетевой объект клиента: создаёт при spawn, уничтожает при despawn.</summary>
    /// <remarks>
    /// Вложен в сервисы, а не стал их базовым классом: в предка потом полезла бы чужая логика.
    /// При запуске подбирает и объекты, появившиеся раньше: сервис может стартовать уже после spawn.
    /// </remarks>
    public sealed class SpawnedObjectTracker<T>
    {
        public delegate bool Creator(NetworkObject networkObject, out T item);

        /// <summary>Приходит при разрыве соединения, когда все объекты уже уничтожены.</summary>
        public event Action Cleared;

        private readonly NetworkManager _network;
        private readonly Creator _tryCreate;
        private readonly Action<T> _destroy;
        private readonly Dictionary<int, T> _itemsByObjectId = new Dictionary<int, T>();

        public SpawnedObjectTracker(NetworkManager network, Creator tryCreate, Action<T> destroy)
        {
            _network = network;
            _tryCreate = tryCreate;
            _destroy = destroy;
        }

        public Dictionary<int, T>.ValueCollection Items => _itemsByObjectId.Values;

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

            DestroyAll();
        }

        /// <remarks>Тестам: подкладывает готовый объект без сети.</remarks>
        internal void Add(int objectId, T item)
        {
            _itemsByObjectId.Add(objectId, item);
        }

        private void OnSpawnedAdd(int objectId, NetworkObject networkObject)
        {
            bool isTracked = _itemsByObjectId.ContainsKey(objectId);

            if (networkObject == null || isTracked)
                return;

            if (_tryCreate(networkObject, out T item))
                _itemsByObjectId.Add(objectId, item);
        }

        private void OnSpawnedRemove(int objectId, NetworkObject networkObject)
        {
            if (_itemsByObjectId.Remove(objectId, out T item))
                _destroy(item);
        }

        private void OnSpawnedClear()
        {
            DestroyAll();
            Cleared?.Invoke();
        }

        private void DestroyAll()
        {
            foreach (T item in _itemsByObjectId.Values)
                _destroy(item);

            _itemsByObjectId.Clear();
        }
    }
}
