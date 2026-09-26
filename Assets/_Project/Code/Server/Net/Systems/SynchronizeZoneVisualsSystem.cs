using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>Рассказывает клиентам, где появилась и когда исчезла зона.</summary>
    /// <remarks>
    /// Своего сетевого объекта у зоны нет, поэтому иначе клиент про неё не узнает ничего.
    /// Сообщение уходит один раз: зона не движется. Подключившимся позже зоны досылает
    /// <see cref="SendZonesToNewPlayersSystem"/>.
    /// </remarks>
    public sealed class SynchronizeZoneVisualsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _zoneBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly HashSet<uint> _currentKeys = new();
        private readonly Dictionary<uint, uint> _ownersByKey = new();
        private readonly List<uint> _removedKeys = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byCreationIndex = (left, right) => left.creationIndex.CompareTo(right.creationIndex);
        private readonly GameContext _game;
        private readonly NetworkObjectRegistry _objects;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _zones;

        public SynchronizeZoneVisualsSystem(Contexts contexts, NetworkObjectRegistry objects, CombatCatalog catalog)
        {
            _game = contexts.game;
            _objects = objects;
            _catalog = catalog;
            _zones = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Zone, GameMatcher.Position));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> zones = _zones.GetEntities(_zoneBuffer);
            zones.Sort(_byCreationIndex);
            _currentKeys.Clear();

            foreach (GameEntity zone in zones)
                AnnounceIfNew(zone, tick);

            AnnounceRemovedZones();
        }

        private void AnnounceIfNew(GameEntity zone, uint tick)
        {
            uint key = ZoneVisualMessageBuilder.KeyOf(zone);
            uint ownerNetworkId = zone.zone.OwnerNetworkId;
            _currentKeys.Add(key);

            if (_ownersByKey.TryAdd(key, ownerNetworkId) == false)
                return;

            bool hasOwnerBridge = _objects.TryGetBridge(ownerNetworkId, out PlayerNetworkBridge bridge);

            if (hasOwnerBridge && ZoneVisualMessageBuilder.TryBuild(zone, _catalog, tick, out ZoneVisualMessage message))
                bridge.BroadcastZoneSpawn(message);
        }

        private void AnnounceRemovedZones()
        {
            _removedKeys.Clear();

            foreach (uint key in _ownersByKey.Keys)
            {
                if (_currentKeys.Contains(key) == false)
                    _removedKeys.Add(key);
            }

            _removedKeys.Sort();

            foreach (uint key in _removedKeys)
            {
                if (_objects.TryGetBridge(_ownersByKey[key], out PlayerNetworkBridge bridge))
                    bridge.BroadcastZoneRemoved(key);

                _ownersByKey.Remove(key);
            }
        }
    }
}
