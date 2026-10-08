using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <remarks>
    /// Идёт после всех, кто двигает персонажа, иначе флаг описывал бы уже покинутое положение.
    /// Опора — щупом вниз: у стоящего на месте перемещения нет, а на земле он стоит.
    /// </remarks>
    public sealed class MarkGroundedSystem : IteratingSystem
    {
        private readonly IWorld _world;

        public MarkGroundedSystem(Contexts contexts, IWorld world)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Alive)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
            _world = world;
        }

        protected override void Execute(GameEntity entity)
        {
            bool isClimbing = entity.hasClimb && entity.climb.Value.Mode != ClimbMode.None;

            entity.isGrounded = isClimbing == false && VoxelBox.IsSupported(_world, entity.position.Value, entity.capsuleShape.Radius);
        }
    }
}
