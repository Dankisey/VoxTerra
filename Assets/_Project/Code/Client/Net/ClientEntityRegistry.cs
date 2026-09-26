using System.Collections.Generic;

namespace _Project.Code.Client.Net
{
    /// <remarks>
    /// Ключ — <c>ObjectId</c> FishNet, а не <c>NetworkId</c>: номера раздаёт только сервер,
    /// и клиент своих не заводит.
    /// </remarks>
    public sealed class ClientEntityRegistry
    {
        private readonly Dictionary<int, GameEntity> _entitiesByObjectId = new();

        public IReadOnlyCollection<GameEntity> Entities => _entitiesByObjectId.Values;

        public void Register(int objectId, GameEntity entity)
        {
            _entitiesByObjectId[objectId] = entity;
        }

        public bool TryGet(int objectId, out GameEntity entity)
        {
            return _entitiesByObjectId.TryGetValue(objectId, out entity);
        }

        public bool Unregister(int objectId, out GameEntity entity)
        {
            return _entitiesByObjectId.Remove(objectId, out entity);
        }

        public void Clear()
        {
            _entitiesByObjectId.Clear();
        }
    }
}
