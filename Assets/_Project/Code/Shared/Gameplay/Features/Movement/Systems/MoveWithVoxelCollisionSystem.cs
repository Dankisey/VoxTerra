using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Переносит персонажа на накопленную скорость, не давая ему войти в твёрдые блоки.
    /// </summary>
    /// <remarks>
    /// Вся арифметика перемещения и разрешения столкновений живёт в <see cref="MovementStep"/>:
    /// те же строки выполняет предсказание на клиенте, и вторая их копия здесь рано или поздно
    /// разъехалась бы с первой.
    ///
    /// Перемещение и разрешение столкновений слиты в один вызов сознательно: подшаги требуют
    /// их чередования, а не последовательности, и разнести их по двум системам значило бы
    /// записать позицию дважды за тик.
    /// </remarks>
    public sealed class MoveWithVoxelCollisionSystem : IteratingSystem
    {
        private readonly IWorld _world;
        private readonly MovementSettings _settings;

        public MoveWithVoxelCollisionSystem(Contexts contexts, IWorld world, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(
                GameMatcher.Position,
                GameMatcher.Velocity,
                GameMatcher.CapsuleShape).NoneOf(GameMatcher.PredictedMovement))
        {
            _world = world;
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            float3 position = entity.position.Value;
            float3 velocity = entity.velocity.Value;

            MovementStep.MoveThroughVoxels(
                _world,
                _settings,
                entity.capsuleShape.Radius,
                entity.capsuleShape.Height,
                ref position,
                ref velocity);

            entity.ReplacePosition(position);
            entity.ReplaceVelocity(velocity);
        }
    }
}
