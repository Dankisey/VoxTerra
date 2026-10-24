using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    public sealed class ApplyMoveDirectionSystem : IteratingSystem
    {
        private readonly MovementStep _movementStep;

        public ApplyMoveDirectionSystem(Contexts contexts, MovementStep movementStepDependency)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Direction, GameMatcher.MoveSpeed, GameMatcher.Velocity)
                .NoneOf(GameMatcher.PredictedMovement, GameMatcher.HeldBody)
            )
        {
            _movementStep = movementStepDependency;
        }

        protected override void Execute(GameEntity entity)
        {
            bool isClimbing = entity.hasClimb && entity.climb.Value.Mode != ClimbMode.None;

            if (isClimbing)
                return;

            if (entity.isAlive == false)
            {
                entity.ReplaceVelocity(float3.zero);

                return;
            }

            float3 wanted = entity.hasSteppingUp ? entity.steppingUp.Direction : entity.direction.Value;
            float3 direction = entity.isCanMove ? wanted : float3.zero;
            float3 velocity = _movementStep.WithHorizontalSpeed(entity.velocity.Value, direction, SpeedOf(entity));

            if (entity.hasPendingImpulse)
                velocity += entity.pendingImpulse.Value;

            entity.ReplaceVelocity(velocity);
        }

        private float SpeedOf(GameEntity entity)
        {
            bool isSlowedByWater = entity.isSwimming && entity.hasSwimSpeedShare;

            return isSlowedByWater ? entity.moveSpeed.Value * entity.swimSpeedShare.Value : entity.moveSpeed.Value;
        }
    }
}
