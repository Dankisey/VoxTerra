using System;
using System.Collections.Generic;
using FishNet.Managing;
using FishNet.Object;

namespace _Project.Code.Client.Net
{
    public sealed class SpawnedObjectTracker<T>
    {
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

        public delegate bool Creator(NetworkObject networkObject, out T item);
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

        internal void AddWithoutNetwork(int objectId, T item)
        {
            _itemsByObjectId.Add(objectId, item);
        }

        internal void OnSpawnedRemove(int objectId, NetworkObject networkObject)
        {
            if (_itemsByObjectId.Remove(objectId, out T item))
                _destroy(item);
        }

        internal void OnSpawnedClear()
        {
            DestroyAll();
            Cleared?.Invoke();
        }

        private void OnSpawnedAdd(int objectId, NetworkObject networkObject)
        {
            bool isTracked = _itemsByObjectId.ContainsKey(objectId);

            if (networkObject == null || isTracked)
                return;

            if (_tryCreate(networkObject, out T item))
                _itemsByObjectId.Add(objectId, item);
        }

        private void DestroyAll()
        {
            foreach (T item in _itemsByObjectId.Values)
                _destroy(item);

            _itemsByObjectId.Clear();
        }
    }
}
