using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Ведёт существ на экране: собирает тело на каждый заспавненный объект существа и убирает вместе с ним.</summary>
    /// <remarks>
    /// Как и реестр персонажей, работает и на хосте: тело нужно везде, где есть экран. Существо
    /// узнаётся по метке <see cref="MobNetworkBridge"/>, а его данные вью берёт из компонентов сущности.
    /// </remarks>
    public sealed class MobViewRegistry : IInitializable, IDisposable, ILateTickable
    {
        private readonly NetworkManager _network;
        private readonly MobVisualCatalog _catalog;
        private readonly CreatureAssembler _assembler;
        private readonly IWorld _world;
        private readonly GameContext _game;
        private readonly MobAttackPoser _attackPoser;
        private readonly Dictionary<int, MobView> _views = new Dictionary<int, MobView>();

        public MobViewRegistry(
            NetworkManager network,
            MobVisualCatalog catalog,
            CreatureAssembler assembler,
            IWorld world,
            Contexts contexts,
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
            ISimulationClock clock
        )
        {
            _network = network;
            _catalog = catalog;
            _assembler = assembler;
            _world = world;
            _game = contexts.game;
            _attackPoser = new MobAttackPoser(combat, presentation, clock, catalog.AttackPose);
        }

        public Dictionary<int, MobView>.ValueCollection Views => _views.Values;

        public bool TryGetByNetworkId(uint networkId, out MobView view)
        {
            foreach (KeyValuePair<int, MobView> pair in _views)
            {
                if (pair.Value.NetworkId != networkId)
                    continue;

                view = pair.Value;

                return true;
            }

            view = null;

            return false;
        }

        public void Initialize()
        {
            _network.ClientManager.Objects.OnSpawnedAdd += OnSpawnedAdd;
            _network.ClientManager.Objects.OnSpawnedRemove += OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear += OnSpawnedClear;
        }

        public void Dispose()
        {
            _network.ClientManager.Objects.OnSpawnedAdd -= OnSpawnedAdd;
            _network.ClientManager.Objects.OnSpawnedRemove -= OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear -= OnSpawnedClear;

            DestroyAll();
        }

        public void LateTick()
        {
            float deltaTime = Time.deltaTime;
            uint tick = _network.TimeManager.Tick;
            float alpha = (float)_network.TimeManager.GetTickPercentAsDouble();

            foreach (KeyValuePair<int, MobView> pair in _views)
                pair.Value.Update(deltaTime, tick, alpha);
        }

        private void OnSpawnedAdd(int objectId, NetworkObject networkObject)
        {
            if (networkObject == null || _views.ContainsKey(objectId))
                return;

            bool isCreature = networkObject.TryGetComponent(out MobNetworkBridge _);

            if (isCreature == false || networkObject.TryGetComponent(out EntityReplicator replicator) == false)
                return;

            _views.Add(objectId, new MobView(replicator, _game, _catalog, _assembler, _attackPoser, _world));
        }

        private void OnSpawnedRemove(int objectId, NetworkObject networkObject)
        {
            if (_views.TryGetValue(objectId, out MobView view) == false)
                return;

            view.Destroy();
            _views.Remove(objectId);
        }

        private void OnSpawnedClear()
        {
            DestroyAll();
        }

        private void DestroyAll()
        {
            foreach (KeyValuePair<int, MobView> pair in _views)
                pair.Value.Destroy();

            _views.Clear();
        }
    }
}
