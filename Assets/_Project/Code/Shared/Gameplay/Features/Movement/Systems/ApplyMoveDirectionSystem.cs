using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    public sealed class ApplyMoveDirectionSystem : IteratingSystem
    {
        public ApplyMoveDirectionSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Direction, GameMatcher.MoveSpeed, GameMatcher.Velocity)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
        }

        protected override void Execute(GameEntity entity)
        {
            float3 velocity = MovementStep.WithHorizontalSpeed(entity.velocity.Value, entity.direction.Value, entity.moveSpeed.Value);

            entity.ReplaceVelocity(velocity);
        }
    }
}
