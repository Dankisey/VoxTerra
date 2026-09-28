using System;
using System.Collections.Generic;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Показывает летящие снаряды, не вмешиваясь в авторитетную симуляцию.</summary>
    /// <remarks>
    /// Владелец получает снаряд сразу от своего предсказанного моста, серверное сообщение с тем же
    /// ключом только выравнивает его. Зрители видят лишь серверное, то есть никогда — непринятую стрелу.
    /// </remarks>
    public sealed class ProjectilePresentationService : IInitializable, IDisposable, ITickable
    {
        private const int SOURCE_SHIFT = 32;

        private readonly CombatVisualCatalog _catalog;
        private readonly Material _material;
        private readonly SpawnedBridgeTracker _bridges;
        private readonly Dictionary<ulong, FlyingProjectile> _visuals = new Dictionary<ulong, FlyingProjectile>();
        private readonly List<ulong> _expiredKeys = new List<ulong>();

        public ProjectilePresentationService(NetworkManager network, CombatVisualCatalog catalog, Material material)
        {
            _catalog = catalog;
            _material = material;
            _bridges = new SpawnedBridgeTracker(network, Subscribe, Unsubscribe, DestroyAll);
        }

        public void Initialize()
        {
            _bridges.Start();
        }

        public void Dispose()
        {
            _bridges.Stop();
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
                bool hasExpired = pair.Value.Advance(deltaTime);

                if (hasExpired)
                    _expiredKeys.Add(pair.Key);
            }

            foreach (ulong key in _expiredKeys)
                RemoveVisual(key);
        }

        private void Subscribe(PlayerNetworkBridge bridge)
        {
            bridge.ProjectileSpawned += OnProjectileSpawned;
            bridge.ProjectileCancelled += OnProjectileCancelled;
        }

        private void Unsubscribe(PlayerNetworkBridge bridge)
        {
            bridge.ProjectileSpawned -= OnProjectileSpawned;
            bridge.ProjectileCancelled -= OnProjectileCancelled;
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
            foreach (FlyingProjectile flying in _visuals.Values)
                flying.Destroy();

            _visuals.Clear();
            _expiredKeys.Clear();
        }

        private static ulong KeyOf(uint sourceNetworkId, uint predictionKey)
        {
            return ((ulong)sourceNetworkId << SOURCE_SHIFT) | predictionKey;
        }
    }
}
