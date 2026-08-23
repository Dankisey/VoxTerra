using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Переносит сущность на скорость, накопленную предыдущими системами тика.
    /// Единственное место в проекте, где позиция меняется на величину скорости.
    /// </summary>
    public sealed class MovePositionSystem : IteratingSystem
    {
        public MovePositionSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.Velocity))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            entity.ReplacePosition(entity.position.Value + entity.velocity.Value * SimulationTime.TICK_DELTA);
        }
    }
}
