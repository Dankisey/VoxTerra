using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.EntitasCore
{
    /// <summary>База для систем, которые каждый тик проходят по группе сущностей.</summary>
    /// <remarks>
    /// Группа берётся один раз, обход идёт через буфер — без аллокаций и без поломки, если тело
    /// меняет состав группы. Порядок обхода — порядок создания, он у сервера и клиента разный:
    /// системам, зависящим от порядка, этой базы мало — они сортируют по <c>NetworkId</c>.
    /// </remarks>
    public abstract class IteratingSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 64;

        private readonly IGroup<GameEntity> _entities;
        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);

        protected IteratingSystem(GameContext game, IMatcher<GameEntity> matcher)
        {
            _entities = game.GetGroup(matcher);
        }

        public void Execute()
        {
            foreach (GameEntity entity in _entities.GetEntities(_buffer))
                Execute(entity);
        }

        protected abstract void Execute(GameEntity entity);
    }
}
