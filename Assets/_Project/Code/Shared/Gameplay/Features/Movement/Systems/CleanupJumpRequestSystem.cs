using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Снимает однотиковый запрос прыжка в конце тика.
    /// </summary>
    /// <remarks>
    /// Реализует ICleanupSystem, а не IExecuteSystem: очистка обязана произойти после того,
    /// как отработали все системы всех фич, иначе флаг, поставленный вводом, исчезнет
    /// раньше, чем его увидит движение.
    /// </remarks>
    public sealed class CleanupJumpRequestSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly IGroup<GameEntity> _entities;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);

        public CleanupJumpRequestSystem(Contexts contexts)
        {
            _entities = contexts.game.GetGroup(GameMatcher.AllOf(GameMatcher.JumpRequest)
                .NoneOf(GameMatcher.PredictedMovement));
        }

        public void Cleanup()
        {
            List<GameEntity> entities = _entities.GetEntities(_buffer);

            for (int i = 0; i < entities.Count; i++)
                entities[i].isJumpRequest = false;
        }
    }
}
