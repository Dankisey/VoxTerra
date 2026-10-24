using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Net.Messages;
using Entitas;

namespace _Project.Code.Server.Net.Systems
{
    public sealed class SendLastingCombatVisualsToNewPlayersSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _zoneBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _playerBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _projectileBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly HashSet<uint> _knownPlayers = new();
        private readonly List<uint> _leftPlayers = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byCreationIndex = (left, right) => left.creationIndex.CompareTo(right.creationIndex);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly Comparison<GameEntity> _byProjectileKey;
        private readonly GameContext _game;
        private readonly ICombatVisualSender _sender;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _zones;
        private readonly IGroup<GameEntity> _players;
        private readonly IGroup<GameEntity> _restingProjectiles;
        private readonly ProjectileVisualMessageBuilder _projectileVisualMessageBuilder;
        private readonly ZoneVisualMessageBuilder _zoneVisualMessageBuilder;

        public SendLastingCombatVisualsToNewPlayersSystem(Contexts contexts, ICombatVisualSender sender, CombatCatalog catalog,
            ProjectileVisualMessageBuilder projectileVisualMessageBuilderDependency,
            ZoneVisualMessageBuilder zoneVisualMessageBuilderDependency
        )
        {
            _projectileVisualMessageBuilder = projectileVisualMessageBuilderDependency;
            _byProjectileKey = _projectileVisualMessageBuilder.CompareKeys;
            _zoneVisualMessageBuilder = zoneVisualMessageBuilderDependency;
            _game = contexts.game;
            _sender = sender;
            _catalog = catalog;
            _zones = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Zone, GameMatcher.Position));
            _players = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Player, GameMatcher.NetworkId));
            _restingProjectiles = _game.GetGroup(GameMatcher.AllOf(
                GameMatcher.Projectile, GameMatcher.ProjectileResting, GameMatcher.Position, GameMatcher.Velocity
            ));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> zones = _zones.GetEntities(_zoneBuffer);
            List<GameEntity> players = _players.GetEntities(_playerBuffer);
            List<GameEntity> projectiles = _restingProjectiles.GetEntities(_projectileBuffer);
            zones.Sort(_byCreationIndex);
            players.Sort(_byNetworkId);
            projectiles.Sort(_byProjectileKey);
            ForgetLeftPlayers();

            foreach (GameEntity player in players)
                SendVisualsIfNew(player.networkId.Value, zones, projectiles, tick);
        }

        private void SendVisualsIfNew(uint networkId, List<GameEntity> zones, List<GameEntity> projectiles, uint tick)
        {
            bool isKnown = _knownPlayers.Contains(networkId);

            bool canSend = _sender.CanSendToPlayer(networkId);

            if (isKnown || canSend == false)
                return;

            foreach (GameEntity zone in zones)
            {
                if (_zoneVisualMessageBuilder.TryBuild(zone, _catalog, tick, out ZoneVisualMessage message) == false)
                    continue;

                if (_sender.TrySendZoneSnapshot(networkId, message) == false)
                    return;
            }

            foreach (GameEntity projectile in projectiles)
            {
                if (_projectileVisualMessageBuilder.TryBuildRest(_game, projectile, tick, out ProjectileRestMessage rest) == false)
                    continue;

                if (_sender.TrySendProjectileRestSnapshot(networkId, rest) == false)
                    return;
            }

            _knownPlayers.Add(networkId);
        }

        private void ForgetLeftPlayers()
        {
            _leftPlayers.Clear();

            foreach (uint networkId in _knownPlayers)
            {
                bool hasLeft = _sender.CanSendToPlayer(networkId) == false;

                if (hasLeft)
                    _leftPlayers.Add(networkId);
            }

            foreach (uint networkId in _leftPlayers)
                _knownPlayers.Remove(networkId);
        }
    }
}
