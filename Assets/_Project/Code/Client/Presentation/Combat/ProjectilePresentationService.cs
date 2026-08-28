using System;
using System.Collections.Generic;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Показывает transient-стрелы, не вмешиваясь в авторитетную симуляцию.</summary>
    /// <remarks>
    /// Владелец получает событие сразу из своего предсказанного моста; серверное сообщение
    /// с тем же ключом только выравнивает положение и скорость. Зрители получают только
    /// серверное сообщение, поэтому никогда не увидят непринятую сервером стрелу.
    /// </remarks>
    public sealed class ProjectilePresentationService : IInitializable, IDisposable, ITickable
    {
        private const float SHAFT_RADIUS = 0.025f;
        private const float SHAFT_HALF_LENGTH = 0.25f;

        private readonly NetworkManager _network;
        private readonly Dictionary<int, PlayerNetworkBridge> _bridges = new Dictionary<int, PlayerNetworkBridge>();
        private readonly Dictionary<ulong, ProjectileVisual> _visuals = new Dictionary<ulong, ProjectileVisual>();
        private readonly List<ulong> _expiredKeys = new List<ulong>();

        public ProjectilePresentationService(NetworkManager network)
        {
            _network = network;
        }

        public void Initialize()
        {
            _network.ClientManager.Objects.OnSpawnedAdd += OnSpawnedAdd;
            _network.ClientManager.Objects.OnSpawnedRemove += OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear += OnSpawnedClear;

            foreach (KeyValuePair<int, NetworkObject> pair in _network.ClientManager.Objects.Spawned)
                OnSpawnedAdd(pair.Key, pair.Value);
        }

        public void Dispose()
        {
            _network.ClientManager.Objects.OnSpawnedAdd -= OnSpawnedAdd;
            _network.ClientManager.Objects.OnSpawnedRemove -= OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear -= OnSpawnedClear;

            foreach (KeyValuePair<int, PlayerNetworkBridge> pair in _bridges)
                Unsubscribe(pair.Value);

            _bridges.Clear();
            DestroyAll();
        }

        public void Tick()
        {
            float deltaTime = Time.deltaTime;

            if (deltaTime <= 0f)
                return;

            _expiredKeys.Clear();

            foreach (KeyValuePair<ulong, ProjectileVisual> pair in _visuals)
            {
                if (pair.Value.Advance(deltaTime) == false)
                    continue;

                _expiredKeys.Add(pair.Key);
            }

            for (int index = 0; index < _expiredKeys.Count; index++)
                RemoveVisual(_expiredKeys[index]);
        }

        private void OnSpawnedAdd(int objectId, NetworkObject networkObject)
        {
            if (networkObject == null || _bridges.ContainsKey(objectId))
                return;

            if (networkObject.TryGetComponent(out PlayerNetworkBridge bridge) == false)
                return;

            _bridges.Add(objectId, bridge);
            bridge.ProjectileSpawned += OnProjectileSpawned;
            bridge.ProjectileCancelled += OnProjectileCancelled;
        }

        private void OnSpawnedRemove(int objectId, NetworkObject networkObject)
        {
            if (_bridges.TryGetValue(objectId, out PlayerNetworkBridge bridge) == false)
                return;

            Unsubscribe(bridge);
            _bridges.Remove(objectId);
        }

        private void OnSpawnedClear()
        {
            foreach (KeyValuePair<int, PlayerNetworkBridge> pair in _bridges)
                Unsubscribe(pair.Value);

            _bridges.Clear();
            DestroyAll();
        }

        private void OnProjectileSpawned(ProjectileVisualMessage message)
        {
            ulong key = KeyOf(message.SourceNetworkId, message.PredictionKey);

            if (_visuals.TryGetValue(key, out ProjectileVisual visual))
            {
                visual.Apply(message);

                return;
            }

            _visuals.Add(key, new ProjectileVisual(message, SHAFT_RADIUS, SHAFT_HALF_LENGTH));
        }

        private void OnProjectileCancelled(uint sourceNetworkId, uint predictionKey)
        {
            RemoveVisual(KeyOf(sourceNetworkId, predictionKey));
        }

        private void RemoveVisual(ulong key)
        {
            if (_visuals.TryGetValue(key, out ProjectileVisual visual) == false)
                return;

            visual.Destroy();
            _visuals.Remove(key);
        }

        private void DestroyAll()
        {
            foreach (KeyValuePair<ulong, ProjectileVisual> pair in _visuals)
                pair.Value.Destroy();

            _visuals.Clear();
            _expiredKeys.Clear();
        }

        private void Unsubscribe(PlayerNetworkBridge bridge)
        {
            bridge.ProjectileSpawned -= OnProjectileSpawned;
            bridge.ProjectileCancelled -= OnProjectileCancelled;
        }

        private static ulong KeyOf(uint sourceNetworkId, uint predictionKey)
        {
            return ((ulong)sourceNetworkId << 32) | predictionKey;
        }

        private sealed class ProjectileVisual
        {
            private readonly GameObject _object;

            private Vector3 _velocity;
            private float _gravity;
            private float _remainingSeconds;

            public ProjectileVisual(ProjectileVisualMessage message, float shaftRadius, float shaftHalfLength)
            {
                _object = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _object.name = "ProjectileVisual";
                _object.transform.localScale = new Vector3(shaftRadius, shaftHalfLength, shaftRadius);

                if (_object.TryGetComponent(out Collider collider))
                    collider.enabled = false;

                Apply(message);
            }

            public void Apply(ProjectileVisualMessage message)
            {
                _object.transform.position = message.Position;
                _velocity = message.Velocity;
                _gravity = message.Gravity;
                _remainingSeconds = message.LifetimeSeconds;
                RotateAlongVelocity();
            }

            /// <summary>Возвращает <c>true</c>, когда visual пора убрать по страховочному lifetime.</summary>
            public bool Advance(float deltaTime)
            {
                _velocity.y += _gravity * deltaTime;
                _object.transform.position += _velocity * deltaTime;
                _remainingSeconds -= deltaTime;
                RotateAlongVelocity();

                return _remainingSeconds <= 0f;
            }

            public void Destroy()
            {
                UnityEngine.Object.Destroy(_object);
            }

            private void RotateAlongVelocity()
            {
                if (_velocity.sqrMagnitude <= 0f)
                    return;

                _object.transform.rotation = Quaternion.FromToRotation(Vector3.up, _velocity.normalized);
            }
        }
    }
}
