using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.EntitasCore
{
    /// <summary>
    /// База для систем, которые каждый тик проходят по группе сущностей.
    /// </summary>
    /// <remarks>
    /// Существует ради двух вещей, которые легко забыть и трудно заметить по последствиям.
    /// Первая: группа берётся один раз в конструкторе — <c>GetGroup</c> в теле тика заново
    /// строит матчер и ищет группу в словаре. Вторая: обход идёт через переиспользуемый
    /// буфер, поэтому система не аллоцирует массив каждый тик и не ломается, если тело
    /// добавит или снимет компонент, по которому группа собрана.
    ///
    /// Порядок обхода здесь — порядок создания сущностей в контексте, а он на сервере
    /// и на клиенте разный. Системам, результат которых от порядка зависит (расталкивание
    /// капсул, конфликт за общий ресурс, урон по площади), этой базы недостаточно:
    /// они обязаны сначала отсортировать сущности по <c>NetworkId</c>.
    /// </remarks>
    public abstract class IteratingSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 64;

        private readonly IGroup<GameEntity> _entities;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);

        protected IteratingSystem(GameContext game, IMatcher<GameEntity> matcher)
        {
            _entities = game.GetGroup(matcher);
        }

        public void Execute()
        {
            List<GameEntity> entities = _entities.GetEntities(_buffer);

            for (int i = 0; i < entities.Count; i++)
                Execute(entities[i]);
        }

        protected abstract void Execute(GameEntity entity);
    }
}
