using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Object;
using Zenject;

namespace _Project.Code.Client.Net
{
    /// <summary>
    /// Заводит на клиенте сущность-зеркало на каждый сетевой объект игрока и существа.
    /// </summary>
    /// <remarks>
    /// Зеркало только читается: симуляцию шагает сервер, а своего персонажа переигрывает мост.
    /// На хосте зеркал нет вовсе — серверные сущности уже лежат в том же контексте, и копия
    /// с тем же <c>NetworkId</c> уронила бы первичный индекс.
    /// </remarks>
    public sealed class ClientEntityMirror : IInitializable, IDisposable
    {
        private readonly List<GameEntity> _buffer = new();
        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly ClientEntityRegistry _registry;
        private readonly IWorld _world;
        private readonly MovementSettings _movement;
        private readonly CombatCatalog _combatCatalog;

        public ClientEntityMirror(
            NetworkManager network,
            Contexts contexts,
            ClientEntityRegistry registry,
            IWorld world,
            MovementSettings movement,
            CombatCatalog combatCatalog
        )
        {
            _network = network;
            _game = contexts.game;
            _registry = registry;
            _world = world;
            _movement = movement;
            _combatCatalog = combatCatalog;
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

        private void OnSpawnedAdd(int objectId, NetworkObject networkObject)
        {
            bool isHost = _network.IsServerStarted;
            bool isAlreadyMirrored = _registry.TryGet(objectId, out GameEntity _);

            if (isHost || isAlreadyMirrored || networkObject == null)
                return;

            if (networkObject.TryGetComponent(out PlayerNetworkBridge player))
                MirrorPlayer(objectId, player);
            else if (networkObject.TryGetComponent(out MobNetworkBridge mob))
                MirrorMob(objectId, mob);
        }

        private void MirrorPlayer(int objectId, PlayerNetworkBridge bridge)
        {
            GameEntity entity = CreateMirror();
            entity.isPlayer = true;
            _registry.Register(objectId, entity);

            // Объекты FishNet контейнер не обрабатывает, поэтому мир и настройки мост получает здесь.
            bridge.LinkEntity(entity, _world, _movement, _combatCatalog);
        }

        /// <remarks>Существу зеркало нужно ради номера и множителей урона: по ним цифра попадания совпадает с серверной.</remarks>
        private void MirrorMob(int objectId, MobNetworkBridge bridge)
        {
            GameEntity entity = CreateMirror();
            entity.isMob = true;
            _registry.Register(objectId, entity);

            bridge.LinkEntity(entity);
        }

        private void OnSpawnedRemove(int objectId, NetworkObject networkObject)
        {
            if (_registry.Unregister(objectId, out GameEntity entity))
                Destroy(entity);
        }

        /// <remarks>Приходит при разрыве: без уборки после переподключения остались бы зеркала прошлой сессии.</remarks>
        private void OnSpawnedClear()
        {
            DestroyAll();
        }

        /// <remarks>
        /// <c>NetworkId</c> здесь нет: его выдаёт только сервер, и мост проставит его, когда приедет поле.
        /// Других компонентов тоже нет — компонент с нулями выглядел бы как данные.
        /// </remarks>
        private GameEntity CreateMirror()
        {
            GameEntity entity = _game.CreateEntity();
            entity.isClientMirror = true;

            return entity;
        }

        private void DestroyAll()
        {
            _buffer.Clear();
            _buffer.AddRange(_registry.Entities);
            _registry.Clear();

            foreach (GameEntity entity in _buffer)
                Destroy(entity);

            _buffer.Clear();
        }

        private static void Destroy(GameEntity entity)
        {
            if (entity == null || entity.isEnabled == false)
                return;

            entity.Destroy();
        }
    }
}
