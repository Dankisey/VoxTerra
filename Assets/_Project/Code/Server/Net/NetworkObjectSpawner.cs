using System;
using System.Collections.Generic;
using _Project.Code.Shared.Net.Replication;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Object;
using FishNet.Transporting;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Server.Net
{
    public sealed class NetworkObjectSpawner : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly NetworkObjectRegistry _objects;
        private readonly DiContainer _container;
        private readonly GameContext _game;
        private readonly List<uint> _networkIds = new();

        public NetworkObjectSpawner(NetworkManager network, NetworkObjectRegistry objects, DiContainer container, Contexts contexts)
        {
            _network = network;
            _objects = objects;
            _container = container;
            _game = contexts.game;
        }

        public void Initialize()
        {
            _network.ServerManager.OnServerConnectionState += OnServerConnectionState;
        }

        public void Dispose()
        {
            _network.ServerManager.OnServerConnectionState -= OnServerConnectionState;
        }

        public void Spawn<TBridge>(
            GameEntity entity,
            NetworkObject prefab,
            NetworkConnection owner,
            Action<TBridge> prepareBridge
        )
            where TBridge : NetworkBehaviour
        {
            uint networkId = entity.networkId.Value;
            Vector3 position = entity.position.Value;
            Quaternion rotation = entity.rotation.Value;
            NetworkObject instance = Object.Instantiate(prefab, position, rotation);

            try
            {
                TBridge bridge = RequireComponent<TBridge>(instance);
                EntityReplicator replicator = RequireComponent<EntityReplicator>(instance);
#if UNITY_SERVER
                _container.Inject(bridge);
                _container.Inject(replicator);
#else
                _container.InjectGameObject(instance.gameObject);
#endif
                prepareBridge(bridge);
                replicator.TrackServerEntity(entity);
                _objects.Register(networkId, instance.transform, bridge);
                _network.ServerManager.Spawn(instance, owner);
            }
            catch
            {
                _objects.Unregister(networkId);
                RemoveInstance(instance);
                entity.Destroy();

                throw;
            }
        }

        public void Despawn(GameEntity entity)
        {
            uint networkId = entity.networkId.Value;

            if (_objects.TryGet(networkId, out Transform objectTransform))
                _network.ServerManager.Despawn(objectTransform.gameObject);

            _objects.Unregister(networkId);
            entity.Destroy();
        }

        // FishNet destroys every spawned object when the server stops, without calling Despawn here.
        internal void ForgetObjectsRemovedByServerStop()
        {
            _objects.CopyNetworkIdsTo(_networkIds);

            for (int index = 0; index < _networkIds.Count; index++)
            {
                GameEntity entity = _game.GetEntityWithNetworkId(_networkIds[index]);
                bool isAlive = entity != null && entity.isEnabled;

                if (isAlive)
                    entity.Destroy();
            }

            _objects.Clear();
        }

        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Stopped)
                ForgetObjectsRemovedByServerStop();
        }

        private TComponent RequireComponent<TComponent>(NetworkObject instance) where TComponent : Component
        {
            TComponent component = instance.GetComponent<TComponent>();

            if (component == null)
                throw new InvalidOperationException($"Network prefab {instance.name} has no {typeof(TComponent).Name}.");

            return component;
        }

        private void RemoveInstance(NetworkObject instance)
        {
            if (instance.IsSpawned)
            {
                _network.ServerManager.Despawn(instance);
                return;
            }

            if (Application.isPlaying == false)
            {
                Object.DestroyImmediate(instance.gameObject);
                return;
            }

            Object.Destroy(instance.gameObject);
        }
    }
}
