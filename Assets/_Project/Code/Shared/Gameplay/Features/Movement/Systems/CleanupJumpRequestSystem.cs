using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <remarks>Cleanup, а не Execute: флаг обязан дожить, пока его не увидят все фичи тика.</remarks>
    public sealed class CleanupJumpRequestSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly IGroup<GameEntity> _entities;

        public CleanupJumpRequestSystem(Contexts contexts)
        {
            _entities = contexts.game.GetGroup(GameMatcher.AllOf(GameMatcher.JumpRequest).NoneOf(GameMatcher.PredictedMovement));
        }

        public void Cleanup()
        {
            foreach (GameEntity entity in _entities.GetEntities(_buffer))
                entity.isJumpRequest = false;
        }
    }
}
