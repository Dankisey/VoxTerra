using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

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
    /// Здесь же оси камеры превращаются в мировое направление. Клиент присылает оси и угол
    /// взгляда, а не готовый вектор: готовый вектор был бы результатом, а клиент имеет право
    /// сообщать только намерение.
    ///
    /// Длина осей ограничивается тут же, а не на стороне отправителя: клиент не источник
    /// истины, и вектор длиной десять от него ничем не отличается от честного.
    /// </remarks>
    public sealed class ApplyInputToMovementSystem : IteratingSystem
    {
        public ApplyInputToMovementSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Input, GameMatcher.Direction))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            InputCommand command = entity.input.Value;
            entity.ReplaceDirection(ToWorldDirection(command.MoveAxis, command.Yaw));

            if (command.IsJumpRequested)
                entity.isJumpRequest = true;
        }

        private static float3 ToWorldDirection(float2 moveAxis, float yaw)
        {
            float3 localDirection = ClampToUnitLength(moveAxis);

            // Тригонометрия в симуляции допустима: запрет на неё касается генерации мира,
            // где нужна побитовая идентичность между машинами. Предсказанию достаточно
            // воспроизводимости собственного пересчёта на одной машине.
            return math.mul(quaternion.RotateY(yaw), localDirection);
        }

        private static float3 ClampToUnitLength(float2 moveAxis)
        {
            float3 direction = new float3(moveAxis.x, 0f, moveAxis.y);
            float lengthSquared = math.lengthsq(direction);

            if (lengthSquared <= 1f)
                return direction;

            // Нормализация написана явно через sqrt: math.normalize внутри может свернуться
            // в rsqrt, а тот не обязан быть корректно округлён и разъезжается между платформами.
            return direction / math.sqrt(lengthSquared);
        }
    }
}
