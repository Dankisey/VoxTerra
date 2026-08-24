using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Отрывает персонажа от земли: заменяет вертикальную скорость на стартовую скорость прыжка.
    /// Прыжок в воздухе невозможен по составу группы — сущность обязана быть на земле.
    /// </summary>
    public sealed class ApplyJumpSystem : IteratingSystem
    {
        public ApplyJumpSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(
                GameMatcher.JumpRequest,
                GameMatcher.Grounded,
                GameMatcher.JumpSpeed,
                GameMatcher.Velocity).NoneOf(GameMatcher.PredictedMovement))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            entity.ReplaceVelocity(MovementStep.WithJumpSpeed(entity.velocity.Value, entity.jumpSpeed.Value));
            entity.isGrounded = false;
        }
    }
}
