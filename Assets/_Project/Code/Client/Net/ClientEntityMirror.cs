using System;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Object;
using Zenject;

namespace _Project.Code.Client.Net
{
    public sealed class ClientEntityMirror : IInitializable, IDisposable
    {
        private readonly DiContainer _container;
        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly SpawnedObjectTracker<GameEntity> _mirrors;
        private readonly IWorld _world;
        private readonly MovementSettings _movement;
        private readonly CombatCatalog _combatCatalog;

        public ClientEntityMirror(
            NetworkManager network,
            DiContainer container,
            Contexts contexts,
            IWorld world,
            MovementSettings movement,
            CombatCatalog combatCatalog
        )
        {
            _container = container;
            _network = network;
            _game = contexts.game;
            _world = world;
            _movement = movement;
            _combatCatalog = combatCatalog;
            _mirrors = new SpawnedObjectTracker<GameEntity>(network, TryCreateMirror, Destroy);
        }

        public void Initialize()
        {
            _mirrors.Start();
        }

        public void Dispose()
        {
            _mirrors.Stop();
        }

        private bool TryCreateMirror(NetworkObject networkObject, out GameEntity entity)
        {
            entity = null;
            bool isHost = _network.IsServerStarted;

            if (isHost || networkObject.TryGetComponent(out EntityReplicator replicator) == false)
                return false;

            _container.InjectGameObject(replicator.gameObject);
            entity = CreateMirror();
            replicator.LinkMirror(entity);
            LinkPlayerBridge(networkObject, entity);

            return true;
        }

        private void LinkPlayerBridge(NetworkObject networkObject, GameEntity entity)
        {
            if (networkObject.TryGetComponent(out PlayerNetworkBridge player))
                player.LinkEntity(entity, _game, _world, _movement, _combatCatalog);
        }

        private GameEntity CreateMirror()
        {
            GameEntity entity = _game.CreateEntity();
            entity.isClientMirror = true;

            return entity;
        }

        private void Destroy(GameEntity entity)
        {
            if (entity == null || entity.isEnabled == false)
                return;

            entity.Destroy();
        }
    }
}
