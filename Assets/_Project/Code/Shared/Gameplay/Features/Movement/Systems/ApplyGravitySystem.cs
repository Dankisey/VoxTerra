using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Разгоняет вниз всё, что не стоит на земле.
    /// </summary>
    /// <remarks>
    /// Шаг времени — константа тика, а не Time.deltaTime: иначе игрок с 30 кадрами
    /// и игрок с 240 живут в разной физике, а переигрывание тика перестаёт сходиться.
    /// </remarks>
    public sealed class ApplyGravitySystem : IteratingSystem
    {
        public ApplyGravitySystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Velocity).NoneOf(GameMatcher.Grounded))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            float3 velocity = entity.velocity.Value;
            float fallSpeed = math.max(
                velocity.y + MovementConstants.GRAVITY * SimulationTime.TICK_DELTA,
                MovementConstants.TERMINAL_FALL_SPEED);

            entity.ReplaceVelocity(new float3(velocity.x, fallSpeed, velocity.z));
        }
    }
}
