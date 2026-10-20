using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    public sealed class ApplyMoveDirectionSystem : IteratingSystem
    {
        public ApplyMoveDirectionSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Direction, GameMatcher.MoveSpeed, GameMatcher.Velocity)
                .NoneOf(GameMatcher.PredictedMovement, GameMatcher.HeldBody)
            )
        {
        }

        /// <remarks>
        /// Начатый подъём на ступень доводится до конца: отпущенный посреди, он ронял бы тело обратно.
        /// Толчок прибавляется поверх ходьбы каждый тик, пока не погаснет (<see cref="DecayPendingImpulsesSystem"/>),
        /// как в шаге игрока: положенный в скорость один раз, он стирался бы ходьбой следующего тика.
        /// </remarks>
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
            float3 velocity = MovementStep.WithHorizontalSpeed(entity.velocity.Value, direction, SpeedOf(entity));

            if (entity.hasPendingImpulse)
                velocity += entity.pendingImpulse.Value;

            entity.ReplaceVelocity(velocity);
        }

        private static float SpeedOf(GameEntity entity)
        {
            bool isSlowedByWater = entity.isSwimming && entity.hasSwimSpeedShare;

            return isSlowedByWater ? entity.moveSpeed.Value * entity.swimSpeedShare.Value : entity.moveSpeed.Value;
        }
    }
}
