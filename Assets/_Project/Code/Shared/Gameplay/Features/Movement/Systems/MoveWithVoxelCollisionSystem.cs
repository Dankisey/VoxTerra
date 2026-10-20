using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <remarks>Перемещение и столкновения в одном вызове: подшаги требуют их чередования.</remarks>
    public sealed class MoveWithVoxelCollisionSystem : IteratingSystem
    {
        private readonly IWorld _world;
        private readonly MovementSettings _settings;

        public MoveWithVoxelCollisionSystem(Contexts contexts, IWorld world, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.Velocity, GameMatcher.CapsuleShape, GameMatcher.Alive)
                .NoneOf(GameMatcher.PredictedMovement, GameMatcher.HeldBody)
            )
        {
            _world = world;
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            bool isClimbing = entity.hasClimb && entity.climb.Value.Mode != ClimbMode.None;

            if (isClimbing)
                return;

            float3 position = entity.position.Value;
            float3 velocity = entity.velocity.Value;
            float halfWidth = entity.capsuleShape.Radius;
            float height = entity.capsuleShape.Height;

            MovementStep.MoveThroughVoxels(_world, _settings, halfWidth, height, ref position, ref velocity);

            entity.ReplacePosition(position);
            entity.ReplaceVelocity(velocity);
        }
    }
}
