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
            float3 direction = entity.isCanMove ? entity.direction.Value : float3.zero;
            float3 velocity = entity.isAlive
                ? MovementStep.WithHorizontalSpeed(entity.velocity.Value, direction, entity.moveSpeed.Value)
                : float3.zero;

            entity.ReplaceVelocity(velocity);
        }
    }
}
