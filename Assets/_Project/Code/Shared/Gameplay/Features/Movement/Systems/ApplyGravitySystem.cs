using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>Вертикаль тела: разрешённый полёт к заданной высоте либо обычная гравитация.</summary>
    /// <remarks>
    /// Группа требует <c>CapsuleShape</c>, то есть тело, а не просто скорость: без этого
    /// в неё попадала стрела и падала с двойной гравитацией — своей и этой.
    /// </remarks>
    public sealed class ApplyGravitySystem : IteratingSystem
    {
        private readonly MovementSettings _settings;

        public ApplyGravitySystem(Contexts contexts, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.Velocity, GameMatcher.CapsuleShape, GameMatcher.Alive)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            bool canFly = entity.hasFlight && entity.isCanMove;

            if (canFly)
            {
                float3 velocity = entity.velocity.Value;
                velocity.y = FlightStep.CalculateVerticalSpeed(entity.position.Value.y, velocity.y, entity.flight);
                entity.ReplaceVelocity(velocity);

                return;
            }

            if (entity.isGrounded)
                return;

            entity.ReplaceVelocity(MovementStep.Fall(entity.velocity.Value, _settings));
        }
    }
}
