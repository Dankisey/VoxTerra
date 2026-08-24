using System.Collections.Generic;

namespace _Project.Code.Client.Net
{
    /// <summary>
    /// Соответствие «сетевой объект — зеркальная сущность» на клиенте.
    /// </summary>
    /// <remarks>
    /// Клиентский двойник серверного <c>NetworkObjectRegistry</c> и заведён по той же причине:
    /// ссылка на объект сцены никогда не лежит в компоненте Entitas, поэтому связь между
    /// сетевым объектом и сущностью держит сервис.
    ///
    /// Ключ — <c>ObjectId</c> из FishNet, а не выданный нами идентификатор. Раздача
    /// идентификаторов серверная, и <c>NetworkIdAllocator</c> на клиенте не работает и работать
    /// не должен: два процесса, раздающие номера независимо, дадут разные номера одному
    /// и тому же игроку.
    /// </remarks>
    public sealed class ClientEntityRegistry
    {
        private readonly Dictionary<int, GameEntity> _entitiesByObjectId = new Dictionary<int, GameEntity>();

        /// <summary>Все зеркальные сущности. Нужно только уборке: по одной их снимают через <see cref="Unregister"/>.</summary>
        public IReadOnlyCollection<GameEntity> Entities => _entitiesByObjectId.Values;

        public int Count => _entitiesByObjectId.Count;

        public void Register(int objectId, GameEntity entity)
        {
            _entitiesByObjectId[objectId] = entity;
        }

        public bool TryGet(int objectId, out GameEntity entity)
        {
            return _entitiesByObjectId.TryGetValue(objectId, out entity);
        }

        /// <summary>Снимает связь и отдаёт снятую сущность, если она была.</summary>
        public bool Unregister(int objectId, out GameEntity entity)
        {
            if (_entitiesByObjectId.TryGetValue(objectId, out entity) == false)
                return false;

            _entitiesByObjectId.Remove(objectId);

            return true;
        }

        public void Clear()
        {
            _entitiesByObjectId.Clear();
        }
    }
}
