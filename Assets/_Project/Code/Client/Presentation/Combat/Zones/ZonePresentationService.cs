using System;
using System.Collections.Generic;
using _Project.Code.Shared.Net.Messages;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat.Zones
{
    /// <summary>Показывает области зон: облако дыма и кольцо ловушки.</summary>
    /// <remarks>
    /// Зона живёт на сервере, сюда приезжают только «появилась» и «исчезла». Срок приходит
    /// в сообщении, и по нему область убирается сама: потока состояния у зоны нет, и потерянное
    /// «исчезла» оставило бы её стоять навсегда.
    /// </remarks>
    public sealed class ZonePresentationService : IInitializable, IDisposable, ITickable
    {
        private readonly NetworkManager _network;
        private readonly CombatVisualCatalog _catalog;
        private readonly Material _material;
        private readonly Material _propMaterial;
        private readonly Dictionary<uint, ZoneArea> _areas = new Dictionary<uint, ZoneArea>();
        private readonly List<uint> _expiredKeys = new List<uint>();
        private readonly MissingVisualLog _missingVisuals = new MissingVisualLog("Зоны");

        public ZonePresentationService(
            NetworkManager network,
            CombatVisualCatalog catalog,
            Material material,
            Material propMaterial
        )
        {
            _network = network;
            _catalog = catalog;
            _material = material;
            _propMaterial = propMaterial;
        }

        public void Initialize()
        {
            _network.ClientManager.RegisterBroadcast<ZoneVisualMessage>(OnZoneSpawned);
            _network.ClientManager.RegisterBroadcast<ZoneRemovedMessage>(OnZoneRemoved);
            _network.ClientManager.Objects.OnSpawnedClear += DestroyAll;
        }

        public void Dispose()
        {
            _network.ClientManager.UnregisterBroadcast<ZoneVisualMessage>(OnZoneSpawned);
            _network.ClientManager.UnregisterBroadcast<ZoneRemovedMessage>(OnZoneRemoved);
            _network.ClientManager.Objects.OnSpawnedClear -= DestroyAll;
            DestroyAll();
        }

        public void Tick()
        {
            float deltaTime = Time.deltaTime;

            if (deltaTime <= 0f)
                return;

            _expiredKeys.Clear();

            foreach (KeyValuePair<uint, ZoneArea> pair in _areas)
            {
                pair.Value.Advance(deltaTime);
                bool hasExpired = pair.Value.IsFinished;

                if (hasExpired)
                    _expiredKeys.Add(pair.Key);
            }

            foreach (uint key in _expiredKeys)
                RemoveArea(key);
        }

        private void OnZoneSpawned(ZoneVisualMessage message, Channel channel)
        {
            if (_areas.ContainsKey(message.Key))
                return;

            if (_catalog.TryGetZone(message.DefinitionId, out ZoneVisual visual) == false)
            {
                _missingVisuals.Report(message.DefinitionId);

                return;
            }

            _areas.Add(message.Key, new ZoneArea(message, visual, _material, _propMaterial));
        }

        private void OnZoneRemoved(ZoneRemovedMessage message, Channel channel)
        {
            RemoveArea(message.Key);
        }

        private void RemoveArea(uint key)
        {
            if (_areas.TryGetValue(key, out ZoneArea area) == false)
                return;

            area.Destroy();
            _areas.Remove(key);
        }

        private void DestroyAll()
        {
            foreach (ZoneArea area in _areas.Values)
                area.Destroy();

            _areas.Clear();
            _expiredKeys.Clear();
        }
    }
}
