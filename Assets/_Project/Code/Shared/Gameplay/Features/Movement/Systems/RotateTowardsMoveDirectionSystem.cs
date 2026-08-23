using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Доворачивает персонажа в сторону движения.
    /// </summary>
    /// <remarks>
    /// Поворот — часть симуляции, а не отображения: от него зависит, куда полетит атака
    /// и куда смотрит хитбокс, а значит, его обязан считать сервер и обязан воспроизводить
    /// клиент при переигрывании. Тригонометрия здесь допустима: запрет на неё касается
    /// генерации мира, где нужна побитовая идентичность между машинами, а предсказанию
    /// достаточно воспроизводимости собственного пересчёта.
    /// </remarks>
    public sealed class RotateTowardsMoveDirectionSystem : IteratingSystem
    {
        public RotateTowardsMoveDirectionSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Direction, GameMatcher.Rotation))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            float3 direction = entity.direction.Value;

            if (math.lengthsq(direction) < MovementConstants.MIN_DIRECTION_LENGTH_SQUARED)
                return;

            quaternion target = quaternion.LookRotationSafe(direction, math.up());
            float step = math.saturate(MovementConstants.TURN_RESPONSIVENESS * SimulationTime.TICK_DELTA);

            entity.ReplaceRotation(math.slerp(entity.rotation.Value, target, step));
        }
    }
}
