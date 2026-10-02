using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Каждый кадр зажигает на любом бойце обводку состояния и призрак невидимости по его компонентам.</summary>
    /// <remarks>
    /// Боец — любой сетевой объект с реплицируемой сущностью: игрок, волк, будущий босс. Отдельного
    /// кода под вид нет, поэтому метка на существе видна так же, как на игроке. Состояние берётся
    /// из компонентов сущности по номеру: у хоста это серверная сущность, у клиента — зеркало.
    /// </remarks>
    public sealed class CombatantBodyStatePresentationService : IInitializable, IDisposable, ILateTickable
    {
        private const uint NO_NETWORK_ID = 0u;

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly CombatCatalog _combatCatalog;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly Material _outlineMaterial;
        private readonly Dictionary<int, BodyStatePainter> _paintersByObjectId = new Dictionary<int, BodyStatePainter>();

        public CombatantBodyStatePresentationService(
            NetworkManager network,
            Contexts contexts,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            Material outlineMaterial
        )
        {
            _network = network;
            _game = contexts.game;
            _combatCatalog = combatCatalog;
            _presentationCatalog = presentationCatalog;
            _outlineMaterial = outlineMaterial;
        }

        public void Initialize()
        {
            _network.ClientManager.Objects.OnSpawnedRemove += OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear += OnSpawnedClear;
        }

        public void Dispose()
        {
            _network.ClientManager.Objects.OnSpawnedRemove -= OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear -= OnSpawnedClear;

            DestroyAll();
        }

        public void LateTick()
        {
            uint tick = _network.TimeManager.Tick;
            CombatFeedbackSettings feedback = _presentationCatalog.Feedback;
            CombatCatalogData definitions = _combatCatalog.Definitions;

            foreach (KeyValuePair<int, NetworkObject> pair in _network.ClientManager.Objects.Spawned)
            {
                GameEntity combatant = CombatantOf(pair.Value);

                if (combatant == null)
                    continue;

                CombatantBodyLook look = CombatantBodyLook.Of(combatant, definitions, tick, feedback);
                PainterOf(pair.Key, pair.Value).Paint(look);
            }
        }

        /// <remarks>Номер сущности объекта знает репликатор: это его адрес, а не данные боя.</remarks>
        private GameEntity CombatantOf(NetworkObject networkObject)
        {
            if (networkObject == null || networkObject.TryGetComponent(out EntityReplicator replicator) == false)
                return null;

            uint networkId = replicator.NetworkId;
            GameEntity entity = networkId == NO_NETWORK_ID ? null : _game.GetEntityWithNetworkId(networkId);
            bool isLive = entity != null && entity.isEnabled;

            return isLive ? entity : null;
        }

        private BodyStatePainter PainterOf(int objectId, NetworkObject networkObject)
        {
            if (_paintersByObjectId.TryGetValue(objectId, out BodyStatePainter painter))
                return painter;

            painter = new BodyStatePainter(networkObject.transform, _outlineMaterial);
            _paintersByObjectId.Add(objectId, painter);

            return painter;
        }

        private void OnSpawnedRemove(int objectId, NetworkObject networkObject)
        {
            if (_paintersByObjectId.TryGetValue(objectId, out BodyStatePainter painter) == false)
                return;

            painter.Destroy();
            _paintersByObjectId.Remove(objectId);
        }

        private void OnSpawnedClear()
        {
            DestroyAll();
        }

        private void DestroyAll()
        {
            foreach (BodyStatePainter painter in _paintersByObjectId.Values)
                painter.Destroy();

            _paintersByObjectId.Clear();
        }
    }
}
