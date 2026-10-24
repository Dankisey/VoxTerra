using System;
using Entitas;
using Zenject;

namespace _Project.Code.Shared.Combat.Hitboxes
{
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
