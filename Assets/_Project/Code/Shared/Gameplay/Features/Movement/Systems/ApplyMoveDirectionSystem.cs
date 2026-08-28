using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Задаёт горизонтальную составляющую скорости из направления и скорости персонажа.
    /// Вертикальную составляющую не трогает — ею распоряжаются прыжок и гравитация.
    /// </summary>
    public sealed class ApplyMoveDirectionSystem : IteratingSystem
    {
        public ApplyMoveDirectionSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Direction, GameMatcher.MoveSpeed, GameMatcher.Velocity)
                .NoneOf(GameMatcher.PredictedMovement))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            entity.ReplaceVelocity(MovementStep.WithHorizontalSpeed(
                entity.velocity.Value,
                entity.direction.Value,
                entity.moveSpeed.Value));
        }
    }
}
