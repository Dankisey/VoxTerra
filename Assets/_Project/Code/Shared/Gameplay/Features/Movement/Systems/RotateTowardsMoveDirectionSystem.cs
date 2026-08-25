using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Доворачивает в сторону движения тех, у кого нет взгляда, — мобов.
    /// </summary>
    /// <remarks>
    /// Поворот — часть симуляции, а не отображения: от него зависит, куда полетит атака
    /// и куда смотрит хитбокс, а значит, его обязан считать сервер и обязан воспроизводить
    /// клиент при переигрывании. Сама арифметика доворота лежит в <see cref="MovementStep"/>.
    /// Тригонометрия здесь допустима: запрет на неё касается генерации мира, где нужна
    /// побитовая идентичность между машинами, а предсказанию достаточно воспроизводимости
    /// собственного пересчёта.
    ///
    /// <b>Игроков эта система не касается</b>, и не только из-за исключения по тегу
    /// предсказания: они поворачиваются по углу взгляда, и делает это <c>MovementStep</c>
    /// внутри предсказываемого шага — и на сервере, и у владельца.
    /// </remarks>
    public sealed class RotateTowardsMoveDirectionSystem : IteratingSystem
    {
        private readonly MovementSettings _settings;

        public RotateTowardsMoveDirectionSystem(Contexts contexts, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Direction, GameMatcher.Rotation)
                .NoneOf(GameMatcher.PredictedMovement))
        {
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            float3 direction = entity.direction.Value;

            if (MovementStep.HasMoveDirection(direction) == false)
                return;

            entity.ReplaceRotation(MovementStep.TurnedTowards(entity.rotation.Value, direction, _settings));
        }
    }
}
