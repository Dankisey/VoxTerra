using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Zone;
using _Project.Code.Shared.Net;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>Рассказывает клиентам, где появилась и когда исчезла авторитетная зона.</summary>
    /// <remarks>
    /// Расчёта здесь нет никакого: зону поставила и ведёт общая фича, а слой только сообщает
    /// её наблюдателям. Зона — единственное, что бой создаёт в мире без своего сетевого
    /// объекта, поэтому иначе клиент про неё не узнаёт вообще ничего: и ловушку, и облако дыма
    /// до появления этого слоя можно было проверить только по цифрам урона и по отладочному HUD.
    ///
    /// <b>Ключ — это <c>creationIndex</c> серверной сущности.</b> Своего номера у зоны нет,
    /// и заводить его в компоненте незачем: ключ нужен ровно затем, чтобы связать «появилась»
    /// с «исчезла», и за пределы этого слоя он не уходит. <c>NetworkId</c> зоне не выдаётся —
    /// он принадлежит тому, что участвует в бою как цель.
    ///
    /// Сообщение уходит <b>один раз</b>: зона не движется, и обновлять в ней нечего. Тому,
    /// кто подключился посреди её жизни, оно досылается отдельно — его собственным мостом
    /// и с остаточным сроком, см. <see cref="SendCatchUp"/>.
    /// </remarks>
    public sealed class SynchronizeZoneVisualsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly GameContext _game;
        private readonly NetworkObjectRegistry _objects;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _zones;
        private readonly IGroup<GameEntity> _players;
        private readonly List<GameEntity> _zoneBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _playerBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly HashSet<uint> _currentKeys = new HashSet<uint>();
        private readonly HashSet<uint> _knownPlayers = new HashSet<uint>();
        private readonly List<uint> _leftPlayers = new List<uint>(INITIAL_BUFFER_CAPACITY);
        private readonly Dictionary<uint, uint> _ownersByKey = new Dictionary<uint, uint>();
        private readonly List<uint> _removedKeys = new List<uint>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byCreationIndex =
            (left, right) => left.creationIndex.CompareTo(right.creationIndex);
        private readonly Comparison<GameEntity> _byNetworkId =
            (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public SynchronizeZoneVisualsSystem(Contexts contexts, NetworkObjectRegistry objects, CombatCatalog catalog)
        {
            _game = contexts.game;
            _objects = objects;
            _catalog = catalog;
            _zones = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Zone, GameMatcher.Position));
            _players = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Player, GameMatcher.NetworkId));
        }

        public void Execute()
        {
            List<GameEntity> zones = _zones.GetEntities(_zoneBuffer);
            zones.Sort(_byCreationIndex);
            _currentKeys.Clear();

            uint tick = (uint)_game.simulationTick.Value;

            for (int index = 0; index < zones.Count; index++)
                SynchronizeZone(zones[index], tick);

            RemoveGoneZones();
            SendCatchUp(zones, tick);
        }

        /// <summary>Досылает уже стоящие зоны тем, кто подключился после их появления.</summary>
        /// <remarks>
        /// Новым считается игрок, которого система не видела в прошлом тике. Мост у него может
        /// быть ещё не готов — тогда он не запоминается и попадёт в досылку следующим тиком.
        ///
        /// Ушедшие игроки вычёркиваются, чтобы набор не рос всю сессию, а переподключившийся
        /// получил свою досылку заново.
        /// </remarks>
        private void SendCatchUp(List<GameEntity> zones, uint tick)
        {
            List<GameEntity> players = _players.GetEntities(_playerBuffer);
            players.Sort(_byNetworkId);
            ForgetLeftPlayers(players);

            for (int index = 0; index < players.Count; index++)
            {
                uint networkId = players[index].networkId.Value;

                if (_knownPlayers.Contains(networkId))
                    continue;

                if (_objects.TryGetBridge(networkId, out PlayerNetworkBridge bridge) == false)
                    continue;

                _knownPlayers.Add(networkId);

                for (int zoneIndex = 0; zoneIndex < zones.Count; zoneIndex++)
                {
                    if (TryDescribe(zones[zoneIndex], tick, out ZoneVisualMessage message))
                        bridge.SendZoneSnapshot(message);
                }
            }
        }

        private void ForgetLeftPlayers(List<GameEntity> players)
        {
            if (_knownPlayers.Count == 0)
                return;

            _leftPlayers.Clear();

            foreach (uint networkId in _knownPlayers)
            {
                if (_objects.TryGetBridge(networkId, out PlayerNetworkBridge _) == false)
                    _leftPlayers.Add(networkId);
            }

            for (int index = 0; index < _leftPlayers.Count; index++)
                _knownPlayers.Remove(_leftPlayers[index]);
        }

        /// <summary>Собирает сообщение о зоне с её остаточным сроком жизни.</summary>
        private bool TryDescribe(GameEntity zone, uint tick, out ZoneVisualMessage message)
        {
            ZoneComponent state = zone.zone;
            ZoneDefinition definition = _catalog.Definitions.ZoneById(state.DefinitionId);

            if (definition == null)
            {
                message = default(ZoneVisualMessage);

                return false;
            }

            message = new ZoneVisualMessage(
                (uint)zone.creationIndex,
                state.DefinitionId,
                zone.position.Value,
                definition.Radius,
                definition.Height,
                LifetimeSeconds(state.ExpiresAtTick, tick));

            return true;
        }

        private void SynchronizeZone(GameEntity zone, uint tick)
        {
            uint key = (uint)zone.creationIndex;
            _currentKeys.Add(key);

            if (_ownersByKey.ContainsKey(key))
                return;

            ZoneComponent state = zone.zone;
            _ownersByKey.Add(key, state.OwnerNetworkId);

            if (_objects.TryGetBridge(state.OwnerNetworkId, out PlayerNetworkBridge bridge) == false)
                return;

            if (TryDescribe(zone, tick, out ZoneVisualMessage message))
                bridge.BroadcastZoneSpawn(message);
        }

        private void RemoveGoneZones()
        {
            _removedKeys.Clear();

            foreach (KeyValuePair<uint, uint> pair in _ownersByKey)
            {
                if (_currentKeys.Contains(pair.Key) == false)
                    _removedKeys.Add(pair.Key);
            }

            _removedKeys.Sort();

            for (int index = 0; index < _removedKeys.Count; index++)
            {
                uint key = _removedKeys[index];

                if (_objects.TryGetBridge(_ownersByKey[key], out PlayerNetworkBridge bridge))
                    bridge.BroadcastZoneRemoved(key);

                _ownersByKey.Remove(key);
            }
        }

        private static float LifetimeSeconds(uint expiresAtTick, uint tick)
        {
            return expiresAtTick > tick ? (expiresAtTick - tick) * SimulationTime.TICK_DELTA : 0f;
        }
    }
}
