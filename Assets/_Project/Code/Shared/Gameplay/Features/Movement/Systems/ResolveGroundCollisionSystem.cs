using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Не даёт персонажу уйти ниже земли и гасит скорость падения при касании.
    /// </summary>
    /// <remarks>
    /// Земля пока плоскость <c>y = 0</c>; в вехе M3 её заменит опрос воксельной сетки,
    /// но место в конвейере останется тем же — сразу после перемещения.
    ///
    /// Скорость обнуляется именно здесь, а не в системе флага земли: иначе за несколько
    /// секунд стояния на месте гравитация накопит большую отрицательную скорость,
    /// и первый же шаг с уступа обернётся мгновенным проваливанием сквозь пол.
    /// </remarks>
    public sealed class ResolveGroundCollisionSystem : IteratingSystem
    {
        public ResolveGroundCollisionSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.Velocity))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            float3 position = entity.position.Value;

            if (position.y > MovementConstants.GROUND_HEIGHT)
                return;

            entity.ReplacePosition(new float3(position.x, MovementConstants.GROUND_HEIGHT, position.z));
            float3 velocity = entity.velocity.Value;

            if (velocity.y < 0f)
                entity.ReplaceVelocity(new float3(velocity.x, 0f, velocity.z));
        }
    }
}
