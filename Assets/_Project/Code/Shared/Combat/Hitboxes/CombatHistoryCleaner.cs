using System;
using Entitas;
using Zenject;

namespace _Project.Code.Shared.Combat.Hitboxes
{
    /// <summary>Убирает из истории боя принятые действия уничтоженных сущностей.</summary>
    /// <remarks>
    /// Слушает уничтожение в контексте, а не вызывается из фабрик: игроков, мобов и будущих спавнеров
    /// уничтожают разные места, и каждое забыло бы про историю.
    /// </remarks>
    public sealed class CombatHistoryCleaner : IInitializable, IDisposable
    {
        private readonly GameContext _game;
        private readonly ICombatHistory _history;

        public CombatHistoryCleaner(Contexts contexts, ICombatHistory history)
        {
            _game = contexts.game;
            _history = history;
        }

        public void Initialize()
        {
            _game.OnEntityWillBeDestroyed += OnEntityWillBeDestroyed;
        }

        public void Dispose()
        {
            _game.OnEntityWillBeDestroyed -= OnEntityWillBeDestroyed;
        }

        private void OnEntityWillBeDestroyed(IContext context, IEntity entity)
        {
            GameEntity destroyed = (GameEntity)entity;

            if (destroyed.hasNetworkId == false)
                return;

            _history.Forget(destroyed.networkId.Value);
        }
    }
}
