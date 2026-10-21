using System;
using System.Collections.Generic;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <remarks>
    /// Как и реестр персонажей, работает и на хосте: тело нужно везде, где есть экран. Существо
    /// узнаётся по метке <see cref="MobNetworkBridge"/>, а его данные вью берёт из компонентов сущности.
    /// </remarks>
    public sealed class MobViewRegistry : IInitializable, IDisposable, ILateTickable
    {
        /// <summary>Приходит перед уничтожением вью: держащееся за тело ещё можно убрать.</summary>
        public event Action<MobView> Removed;

        private readonly NetworkManager _network;
        private readonly MobVisualCatalog _catalog;
        private readonly CreatureAssembler _assembler;
        private readonly IWorld _world;
        private readonly GameContext _game;
        private readonly MobAttackPoser _attackPoser;
        private readonly CombatCatalog _combat;
        private readonly ActionPresentationCatalog _presentation;
        private readonly SpawnedObjectTracker<MobView> _views;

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
            _combat = combat;
            _presentation = presentation;
            _views = new SpawnedObjectTracker<MobView>(network, TryCreate, Destroy);
        }

        public Dictionary<int, MobView>.ValueCollection Views => _views.Items;

        public bool TryGetByNetworkId(uint networkId, out MobView view)
        {
            foreach (MobView candidate in _views.Items)
            {
                if (candidate.NetworkId != networkId)
                    continue;

                view = candidate;

                return true;
            }

            view = null;

            return false;
        }

        public void Initialize()
        {
            _views.Start();
        }

        public void Dispose()
        {
            _views.Stop();
        }

        public void LateTick()
        {
            float deltaTime = Time.deltaTime;
            uint tick = _network.TimeManager.Tick;
            float alpha = (float)_network.TimeManager.GetTickPercentAsDouble();

            // До поз: кисть держащего тянется к телу в руке ещё в своей позе.
            foreach (MobView view in _views.Items)
            {
                if (TryGetHolderOf(view, out MobView holder))
                    holder.ReachFor(view);
            }

            foreach (MobView view in _views.Items)
                view.Update(deltaTime, tick, alpha);

            // После поз всех: кисть держащего должна уже стоять в этом кадре.
            foreach (MobView view in _views.Items)
            {
                TryGetHolderOf(view, out MobView holder);
                view.HangOnHolderHand(holder, tick, deltaTime);
                view.UpdateStatusPresentation(tick, deltaTime);
            }
        }

        private bool TryGetHolderOf(MobView view, out MobView holder)
        {
            holder = null;

            return view.TryGetHolderNetworkId(out uint holderNetworkId) && TryGetByNetworkId(holderNetworkId, out holder);
        }

        private bool TryCreate(NetworkObject networkObject, out MobView view)
        {
            view = null;
            bool isCreature = networkObject.TryGetComponent(out MobNetworkBridge _);

            if (isCreature == false || networkObject.TryGetComponent(out EntityReplicator replicator) == false)
                return false;

            view = new MobView(replicator, _game, _catalog, _assembler, _attackPoser, _combat, _presentation, _world);

#if UNITY_EDITOR
            if (networkObject.TryGetComponent(out CombatantGizmos shapes) == false)
                shapes = networkObject.gameObject.AddComponent<CombatantGizmos>();

            shapes.Bind(view, _game);
#endif

            return true;
        }

        private void Destroy(MobView view)
        {
            Removed?.Invoke(view);
            view.Destroy();
        }
    }
}
