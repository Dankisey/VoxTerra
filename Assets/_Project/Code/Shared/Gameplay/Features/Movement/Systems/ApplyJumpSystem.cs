using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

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
                GameMatcher.Velocity))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            float3 velocity = entity.velocity.Value;

            entity.ReplaceVelocity(new float3(velocity.x, entity.jumpSpeed.Value, velocity.z));
            entity.isGrounded = false;
        }
    }
}
