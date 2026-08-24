using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Отмечает персонажей, под ногами у которых есть твёрдый блок.
    /// </summary>
    /// <remarks>
    /// Выполняется после всех систем, которые двигают персонажа, — и после перемещения,
    /// и после разведения перекрытий. Если ставить флаг раньше, он будет описывать
    /// положение, из которого персонажа уже сдвинули, и прыжок начнёт срабатывать через раз.
    ///
    /// Опора ищется щупом вниз, а не берётся из результата перемещения. У персонажа,
    /// стоящего на месте, перемещения нет вовсе: он никуда не двигается и ни во что
    /// не упирается, а на земле при этом стоит.
    /// </remarks>
    public sealed class MarkGroundedSystem : IteratingSystem
    {
        private readonly IWorld _world;

        public MarkGroundedSystem(Contexts contexts, IWorld world)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.CapsuleShape)
                .NoneOf(GameMatcher.PredictedMovement))
        {
            _world = world;
        }

        protected override void Execute(GameEntity entity)
        {
            entity.isGrounded = VoxelBox.IsSupported(_world, entity.position.Value, entity.capsuleShape.Radius);
        }
    }
}
