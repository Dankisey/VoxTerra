using System;
using System.Collections.Generic;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Показывает transient-снаряды, не вмешиваясь в авторитетную симуляцию.</summary>
    /// <remarks>
    /// Владелец получает событие сразу из своего предсказанного моста; серверное сообщение
    /// с тем же ключом только выравнивает положение и скорость. Зрители получают только
    /// серверное сообщение, поэтому никогда не увидят непринятую сервером стрелу.
    ///
    /// <b>Модель берётся по номеру снаряда из клиентского каталога.</b> Раньше сервис получал
    /// один меш на все снаряды — пока снаряд был один, это было правдой, а с появлением
    /// метательного ножа он рисовал нож стрелой.
    /// </remarks>
    public sealed class ProjectilePresentationService : IInitializable, IDisposable, ITickable
    {
        private readonly NetworkManager _network;
        private readonly CombatVisualCatalog _catalog;
        private readonly Material _material;
        private readonly Dictionary<int, PlayerNetworkBridge> _bridges = new Dictionary<int, PlayerNetworkBridge>();
        private readonly Dictionary<ulong, FlyingProjectile> _visuals = new Dictionary<ulong, FlyingProjectile>();
        private readonly List<ulong> _expiredKeys = new List<ulong>();

        public ProjectilePresentationService(NetworkManager network, CombatVisualCatalog catalog, Material material)
        {
            _network = network;
            _catalog = catalog;
            _material = material;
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

            foreach (KeyValuePair<ulong, FlyingProjectile> pair in _visuals)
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

            if (_visuals.TryGetValue(key, out FlyingProjectile flying))
            {
                flying.Apply(message);

                return;
            }

            if (_catalog.TryGetProjectile(message.DefinitionId, out ProjectileVisual visual) == false)
                return;

            _visuals.Add(key, new FlyingProjectile(message, visual.Mesh, _material));
        }

        private void OnProjectileCancelled(uint sourceNetworkId, uint predictionKey)
        {
            RemoveVisual(KeyOf(sourceNetworkId, predictionKey));
        }

        private void RemoveVisual(ulong key)
        {
            if (_visuals.TryGetValue(key, out FlyingProjectile flying) == false)
                return;

            flying.Destroy();
            _visuals.Remove(key);
        }

        private void DestroyAll()
        {
            foreach (KeyValuePair<ulong, FlyingProjectile> pair in _visuals)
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

        /// <summary>Один снаряд на экране: меш, скорость и страховочный срок.</summary>
        private sealed class FlyingProjectile
        {
            private readonly GameObject _object;

            private Vector3 _velocity;
            private float _gravity;
            private float _remainingSeconds;

            /// <remarks>
            /// Модель стрелы нарисована вдоль своей оси Y и с пивотом в середине — ровно так,
            /// как её ждёт <see cref="RotateAlongVelocity"/>. Масштаб не трогается: воксельный
            /// меш уже приходит в метрах.
            /// </remarks>
            public FlyingProjectile(ProjectileVisualMessage message, Mesh mesh, Material material)
            {
                _object = new GameObject("ProjectileVisual");
                _object.AddComponent<MeshFilter>().sharedMesh = mesh;
                _object.AddComponent<MeshRenderer>().sharedMaterial = material;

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
