using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>Доворачивает мобов по намерению взгляда, а без него — по движению.</summary>
    /// <remarks>Игроки поворачиваются по взгляду внутри предсказываемого шага, эта система их не касается.</remarks>
    public sealed class RotateTowardsMoveDirectionSystem : IteratingSystem
    {
        private readonly MovementSettings _settings;

        public RotateTowardsMoveDirectionSystem(Contexts contexts, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.Direction, GameMatcher.Rotation, GameMatcher.CanMove)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            bool isClimbing = entity.hasClimb && entity.climb.Value.Mode != ClimbMode.None;

            if (isClimbing)
            {
                entity.ReplaceRotation(quaternion.RotateY(WallFinder.YawFacing(entity.climb.Value.Wall)));

                return;
            }

            bool keepsAirCourse = entity.isMob && MobTurnRules.CanTurn(entity) == false;

            if (keepsAirCourse)
                return;

            float3 direction = entity.direction.Value;
            bool followsLookGoal = entity.hasMobLookGoal && entity.isCanTurnToLookGoal
                && (entity.mobLookGoal.WhileMoving || MovementStep.HasMoveDirection(direction) == false);

            if (followsLookGoal)
            {
                direction = entity.mobLookGoal.Point - entity.position.Value;
                direction.y = 0f;
            }

            if (MovementStep.HasMoveDirection(direction) == false)
                return;

            quaternion turned = MovementStep.TurnedTowards(entity.rotation.Value, direction, _settings);

            if (entity.hasTurnSpeedLimit)
                turned = MovementStep.TurnedAtMost(entity.rotation.Value, turned, entity.turnSpeedLimit.Value * SimulationTime.TICK_DELTA);

            entity.ReplaceRotation(turned);
        }
    }
}
