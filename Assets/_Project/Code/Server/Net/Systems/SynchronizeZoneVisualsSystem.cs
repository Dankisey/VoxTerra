using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Net.Messages;
using Entitas;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>Рассказывает клиентам, где появилась и когда исчезла зона.</summary>
    /// <remarks>
    /// Своего сетевого объекта у зоны нет, поэтому иначе клиент про неё не узнает ничего.
    /// Сообщение уходит один раз: зона не движется. Подключившимся позже зоны досылает
    /// <see cref="SendLastingCombatVisualsToNewPlayersSystem"/>.
    /// </remarks>
    public sealed class SynchronizeZoneVisualsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _zoneBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly HashSet<uint> _currentKeys = new();
        private readonly HashSet<uint> _knownKeys = new();
        private readonly List<uint> _removedKeys = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byCreationIndex = (left, right) => left.creationIndex.CompareTo(right.creationIndex);
        private readonly GameContext _game;
        private readonly ICombatVisualSender _sender;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _zones;

        public SynchronizeZoneVisualsSystem(Contexts contexts, ICombatVisualSender sender, CombatCatalog catalog)
        {
            _game = contexts.game;
            _sender = sender;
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
            _currentKeys.Add(key);

            bool isKnown = _knownKeys.Contains(key);

            if (isKnown || ZoneVisualMessageBuilder.TryBuild(zone, _catalog, tick, out ZoneVisualMessage message) == false)
                return;

            _knownKeys.Add(key);
            _sender.BroadcastZone(message);
        }

        private void AnnounceRemovedZones()
        {
            _removedKeys.Clear();

            foreach (uint key in _knownKeys)
            {
                if (_currentKeys.Contains(key) == false)
                    _removedKeys.Add(key);
            }

            _removedKeys.Sort();

            foreach (uint key in _removedKeys)
            {
                _sender.RemoveZone(new ZoneRemovedMessage(key));
                _knownKeys.Remove(key);
            }
        }
    }
}
