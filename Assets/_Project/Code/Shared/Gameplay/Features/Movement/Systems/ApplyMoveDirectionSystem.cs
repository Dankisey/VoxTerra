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

        /// <remarks>Начатый подъём на ступень доводится до конца: отпущенный посреди, он ронял бы тело обратно.</remarks>
        protected override void Execute(GameEntity entity)
        {
            float3 wanted = entity.hasSteppingUp ? entity.steppingUp.Direction : entity.direction.Value;
            float3 direction = entity.isCanMove ? wanted : float3.zero;
            float3 velocity = entity.isAlive
                ? MovementStep.WithHorizontalSpeed(entity.velocity.Value, direction, SpeedOf(entity))
                : float3.zero;

            entity.ReplaceVelocity(velocity);
        }

        private static float SpeedOf(GameEntity entity)
        {
            bool isSlowedByWater = entity.isSwimming && entity.hasSwimSpeedShare;

            return isSlowedByWater ? entity.moveSpeed.Value * entity.swimSpeedShare.Value : entity.moveSpeed.Value;
        }
    }
}
