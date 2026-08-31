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
    /// Заводит на клиенте по сущности Entitas на каждый сетевой объект игрока и убирает их
    /// вместе с объектом.
    /// </summary>
    /// <remarks>
    /// Зачем это нужно: на чистом клиенте сущностей до сих пор не было вообще — у чужого
    /// игрока имелся только <c>GameObject</c> с <c>NetworkTransform</c>. Всему, что клиент
    /// собирается делать с игроками (анимация по скорости, а дальше и предсказание своего
    /// персонажа), нужны данные в компонентах, а не в трансформе.
    ///
    /// Зеркало — <b>только чтение</b>. Симуляцию по нему клиент не гоняет: раннер систем
    /// шагает лишь на сервере. Единственным исключением станет собственный персонаж клиента
    /// в предсказании, и переигрывать его тики будет мост, а не системы.
    ///
    /// <b>На хосте зеркала не заводятся вовсе.</b> Хост — это сервер и клиент в одном процессе
    /// с одним контекстом Entitas, и серверные сущности игроков там уже есть. Вторая копия
    /// того же игрока не просто лишняя: у неё был бы тот же <c>NetworkId</c>, что у серверной,
    /// а первичный индекс по нему на совпадении бросает исключение.
    ///
    /// Подписка идёт на события списка заспавненных объектов FishNet, а не на опрос каждый
    /// кадр: список ведёт сам транспорт, и события приходят ровно тогда, когда объект
    /// появился или исчез.
    /// </remarks>
    public sealed class ClientEntityMirror : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly ClientEntityRegistry _registry;
        private readonly IWorld _world;
        private readonly MovementSettings _movement;
        private readonly CombatCatalog _combatCatalog;
        private readonly List<GameEntity> _buffer = new List<GameEntity>();

        public ClientEntityMirror(
            NetworkManager network,
            Contexts contexts,
            ClientEntityRegistry registry,
            IWorld world,
            MovementSettings movement,
            CombatCatalog combatCatalog)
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
            if (_network.IsServerStarted)
                return;

            if (networkObject == null || networkObject.TryGetComponent(out PlayerNetworkBridge bridge) == false)
                return;

            if (_registry.TryGet(objectId, out GameEntity _))
                return;

            GameEntity entity = CreateMirror(objectId);

            _registry.Register(objectId, entity);

            // Мост получает ту же ссылку, что и на сервере: он и есть точка, из которой
            // предсказание двигает собственного персонажа. Мир и настройки идут туда же —
            // объекты FishNet контейнер не обрабатывает, и сам он их не достанет.
            bridge.LinkEntity(entity, _world, _movement, _combatCatalog);
        }

        private void OnSpawnedRemove(int objectId, NetworkObject networkObject)
        {
            if (_registry.Unregister(objectId, out GameEntity entity) == false)
                return;

            Destroy(entity);
        }

        /// <remarks>
        /// Список чистится целиком при разрыве соединения. Сущности обязаны уйти вместе с ним,
        /// иначе после переподключения в контексте останутся зеркала игроков прошлой сессии.
        /// </remarks>
        private void OnSpawnedClear()
        {
            DestroyAll();
        }

        private GameEntity CreateMirror(int objectId)
        {
            GameEntity entity = _game.CreateEntity();

            // Идентификатора здесь нет намеренно. Его выдаёт NetworkIdAllocator сервера,
            // и вывести его клиенту неоткуда: ObjectId FishNet — другое пространство номеров.
            // Настоящий номер проставляет мост, когда приезжает его синхронизируемое поле.
            entity.isPlayer = true;
            entity.isClientMirror = true;

            // Больше в зеркале ничего нет намеренно. Компонент с нулями хуже отсутствующего:
            // он выглядит как данные. Скорость и флаг земли появятся, когда сервер начнёт
            // их присылать.
            return entity;
        }

        private void DestroyAll()
        {
            _buffer.Clear();
            _buffer.AddRange(_registry.Entities);
            _registry.Clear();

            for (int i = 0; i < _buffer.Count; i++)
                Destroy(_buffer[i]);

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
