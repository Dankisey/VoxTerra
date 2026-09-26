using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>Досылает уже стоящие зоны игрокам, подключившимся после их появления.</summary>
    /// <remarks>
    /// Новый — тот, кого система не видела раньше. Мост может быть ещё не готов: тогда игрок
    /// не запоминается и получит досылку следующим тиком. Ушедшие вычёркиваются, чтобы
    /// переподключившийся получил досылку заново.
    /// </remarks>
    public sealed class SendZonesToNewPlayersSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _zoneBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _playerBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly HashSet<uint> _knownPlayers = new();
        private readonly List<uint> _leftPlayers = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byCreationIndex = (left, right) => left.creationIndex.CompareTo(right.creationIndex);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly NetworkObjectRegistry _objects;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _zones;
        private readonly IGroup<GameEntity> _players;

        public SendZonesToNewPlayersSystem(Contexts contexts, NetworkObjectRegistry objects, CombatCatalog catalog)
        {
            _game = contexts.game;
            _objects = objects;
            _catalog = catalog;
            _zones = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Zone, GameMatcher.Position));
            _players = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Player, GameMatcher.NetworkId));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> zones = _zones.GetEntities(_zoneBuffer);
            List<GameEntity> players = _players.GetEntities(_playerBuffer);
            zones.Sort(_byCreationIndex);
            players.Sort(_byNetworkId);
            ForgetLeftPlayers();

            foreach (GameEntity player in players)
                SendZonesIfNew(player.networkId.Value, zones, tick);
        }

        private void SendZonesIfNew(uint networkId, List<GameEntity> zones, uint tick)
        {
            bool isKnown = _knownPlayers.Contains(networkId);

            if (isKnown || _objects.TryGetBridge(networkId, out PlayerNetworkBridge bridge) == false)
                return;

            _knownPlayers.Add(networkId);

            foreach (GameEntity zone in zones)
            {
                if (ZoneVisualMessageBuilder.TryBuild(zone, _catalog, tick, out ZoneVisualMessage message))
                    bridge.SendZoneSnapshot(message);
            }
        }

        private void ForgetLeftPlayers()
        {
            _leftPlayers.Clear();

            foreach (uint networkId in _knownPlayers)
            {
                bool hasLeft = _objects.TryGetBridge(networkId, out PlayerNetworkBridge _) == false;

                if (hasLeft)
                    _leftPlayers.Add(networkId);
            }

            foreach (uint networkId in _leftPlayers)
                _knownPlayers.Remove(networkId);
        }
    }
}
