using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Превращает команду ввода в намерение движения: мировое направление и запрос прыжка.
    /// </summary>
    /// <remarks>
    /// Живёт в Shared, а не рядом с чтением клавиатуры, потому что применение ввода —
    /// часть симуляции: те же строки выполняет сервер по пакету от клиента и клиент при
    /// переигрывании прошлых тиков. Отдельно от чтения устройства это единственный способ
    /// получить одинаковый результат во всех трёх случаях.
    ///
    /// Превращение осей камеры в мировое направление лежит в <see cref="MovementStep"/>:
    /// то же самое делает предсказание на клиенте.
    /// </remarks>
    public sealed class ApplyInputToMovementSystem : IteratingSystem
    {
        public ApplyInputToMovementSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Input, GameMatcher.Direction)
                .NoneOf(GameMatcher.PredictedMovement))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            InputCommand command = entity.input.Value;
            entity.ReplaceDirection(MovementStep.WorldDirectionOf(command.MoveAxis, command.Yaw));

            if (command.IsJumpRequested)
                entity.isJumpRequest = true;
        }
    }
}

