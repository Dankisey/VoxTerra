using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Задаёт горизонтальную составляющую скорости из направления и скорости персонажа.
    /// Вертикальную составляющую не трогает — ею распоряжаются прыжок и гравитация.
    /// </summary>
    public sealed class ApplyMoveDirectionSystem : IteratingSystem
    {
        public ApplyMoveDirectionSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Direction, GameMatcher.Speed, GameMatcher.Velocity))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            float3 horizontal = entity.direction.Value * entity.speed.Value;
            float verticalSpeed = entity.velocity.Value.y;

            entity.ReplaceVelocity(new float3(horizontal.x, verticalSpeed, horizontal.z));
        }
    }
}
