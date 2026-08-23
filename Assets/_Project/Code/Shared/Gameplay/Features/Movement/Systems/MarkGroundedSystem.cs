using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Разрешает столкновение с землёй и выставляет флаг «стоит на земле».
    /// </summary>
    /// <remarks>
    /// Выполняется после перемещения, а не до него: если проверять землю раньше,
    /// персонаж каждый тик будет проваливаться и выталкиваться обратно — на экране
    /// это выглядит как дрожание на границе.
    ///
    /// В срезе земля — плоскость постоянной высоты. В вехе M3 эта система станет
    /// разрешением столкновения капсулы с воксельной сеткой; считать его мы будем
    /// своей арифметикой, потому что откатывать и переигрывать PhysX нельзя.
    /// </remarks>
    public sealed class MarkGroundedSystem : IteratingSystem
    {
        public MarkGroundedSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.Velocity))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            float3 position = entity.position.Value;

            if (position.y > MovementConstants.GROUND_HEIGHT)
            {
                entity.isGrounded = false;

                return;
            }

            entity.ReplacePosition(new float3(position.x, MovementConstants.GROUND_HEIGHT, position.z));
            float3 velocity = entity.velocity.Value;

            if (velocity.y < 0f)
                entity.ReplaceVelocity(new float3(velocity.x, 0f, velocity.z));

            entity.isGrounded = true;
        }
    }
}
