using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>Доворачивает в сторону движения тех, у кого нет взгляда, — мобов.</summary>
    /// <remarks>Игроки поворачиваются по взгляду внутри предсказываемого шага, эта система их не касается.</remarks>
    public sealed class RotateTowardsMoveDirectionSystem : IteratingSystem
    {
        private readonly MovementSettings _settings;

        public RotateTowardsMoveDirectionSystem(Contexts contexts, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Direction, GameMatcher.Rotation, GameMatcher.CanMove)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            float3 direction = entity.direction.Value;

            if (MovementStep.HasMoveDirection(direction))
                entity.ReplaceRotation(MovementStep.TurnedTowards(entity.rotation.Value, direction, _settings));
        }
    }
}
