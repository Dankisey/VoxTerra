using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <remarks>
    /// Группа требует <c>CapsuleShape</c>, то есть тело, а не просто скорость: без этого
    /// в неё попадала стрела и падала с двойной гравитацией — своей и этой.
    /// </remarks>
    public sealed class ApplyGravitySystem : IteratingSystem
    {
        private readonly MovementSettings _settings;

        public ApplyGravitySystem(Contexts contexts, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Velocity, GameMatcher.CapsuleShape)
                .NoneOf(GameMatcher.Grounded, GameMatcher.PredictedMovement)
            )
        {
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            entity.ReplaceVelocity(MovementStep.Fall(entity.velocity.Value, _settings));
        }
    }
}
