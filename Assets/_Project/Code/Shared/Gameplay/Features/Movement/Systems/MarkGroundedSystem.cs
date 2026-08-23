using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Отмечает персонажей, стоящих на земле, по итоговому положению тика.
    /// </summary>
    /// <remarks>
    /// Выполняется после всех систем, которые двигают персонажа, — и после перемещения,
    /// и после разведения перекрытий. Если ставить флаг раньше, он будет описывать
    /// положение, из которого персонажа уже сдвинули, и прыжок начнёт срабатывать через раз.
    /// </remarks>
    public sealed class MarkGroundedSystem : IteratingSystem
    {
        public MarkGroundedSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.Velocity))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            float height = entity.position.Value.y;

            entity.isGrounded = height <= MovementConstants.GROUND_HEIGHT + MovementConstants.GROUND_CONTACT_TOLERANCE;
        }
    }
}
