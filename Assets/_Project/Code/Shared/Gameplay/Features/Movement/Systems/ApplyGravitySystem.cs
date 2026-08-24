using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Разгоняет вниз всё, что не стоит на земле.
    /// </summary>
    /// <remarks>
    /// Арифметика падения лежит в <see cref="MovementStep"/>: те же строки выполняет
    /// предсказание на клиенте.
    /// </remarks>
    public sealed class ApplyGravitySystem : IteratingSystem
    {
        private readonly MovementSettings _settings;

        public ApplyGravitySystem(Contexts contexts, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Velocity)
                .NoneOf(GameMatcher.Grounded, GameMatcher.PredictedMovement))
        {
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            entity.ReplaceVelocity(MovementStep.Fall(entity.velocity.Value, _settings));
        }
    }
}
