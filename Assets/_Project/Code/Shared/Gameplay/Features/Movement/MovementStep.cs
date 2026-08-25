using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>
    /// Вся арифметика движения персонажа: от намерения до новой позиции.
    /// </summary>
    /// <remarks>
    /// Зачем это отдельно от систем. Системы идут по группе сущностей, а предсказание
    /// считает движение <b>одной</b> сущности за <b>один</b> тик и вызывается не раннером,
    /// а мостом. Чтобы обе дороги давали одинаковый результат, арифметика обязана лежать
    /// в одном месте — здесь. Системы движения стали тонкими обёртками над этими функциями
    /// и своих формул не содержат: продублированная формула рано или поздно разъезжается,
    /// и выглядит это как постоянная коррекция предсказания.
    ///
    /// <b>Расталкивания капсул здесь нет.</b> Оно многосущностное по природе — двум персонажам
    /// нужно знать друг о друге, — и остаётся отдельной серверной системой. Клиент его
    /// не предсказывает сознательно: позиции чужих игроков у него отстают на RTT,
    /// и предсказание по устаревшим данным дало бы дрожание вместо плавности.
    ///
    /// Отсюда же разница в порядке. На сервере между перемещением и проверкой опоры успевает
    /// отработать расталкивание, у клиента в <see cref="Execute"/> — нет. Расхождение
    /// возможно только в тик, когда персонажи стоят вплотную, и разрешает его обычная
    /// коррекция от сервера.
    /// </remarks>
    public static class MovementStep
    {
        private const int AXIS_X = 0;
        private const int AXIS_Y = 1;
        private const int AXIS_Z = 2;

        /// <summary>
        /// Считает один тик движения одной сущности. Ровно то, что переигрывает предсказание.
        /// </summary>
        public static MovementState Execute(
            MovementState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings)
        {
            state.Direction = WorldDirectionOf(input.MoveAxis, input.Yaw);
            state.IsJumpRequested |= input.IsJumpRequested;

            state.Velocity = WithHorizontalSpeed(state.Velocity, state.Direction, body.Speed);

            if (state.IsJumpRequested && state.IsGrounded)
            {
                state.Velocity = WithJumpSpeed(state.Velocity, body.JumpSpeed);
                state.IsGrounded = false;
            }

            if (state.IsGrounded == false)
                state.Velocity = Fall(state.Velocity, settings);

            MoveThroughVoxels(world, settings, body.Radius, body.Height, ref state.Position, ref state.Velocity);

            state.IsGrounded = VoxelBox.IsSupported(world, state.Position, body.Radius);

            state.Rotation = TurnedTowardsLook(state.Rotation, input.Yaw, settings);

            state.IsJumpRequested = false;

            return state;
        }

        /// <summary>
        /// Превращает оси ввода в мировое направление по углу взгляда.
        /// </summary>
        /// <remarks>
        /// Клиент присылает оси и угол, а не готовый вектор: готовый вектор был бы
        /// результатом, а клиент имеет право сообщать только намерение. Длина ограничивается
        /// здесь же — клиент не источник истины, и вектор длиной десять от него ничем
        /// не отличается от честного.
        ///
        /// Тригонометрия в симуляции допустима: запрет на неё касается генерации мира,
        /// где нужна побитовая идентичность между машинами. Предсказанию достаточно
        /// воспроизводимости собственного пересчёта на одной машине.
        /// </remarks>
        public static float3 WorldDirectionOf(float2 moveAxis, float yaw)
        {
            return math.mul(quaternion.RotateY(yaw), ClampToUnitLength(moveAxis));
        }

        /// <summary>
        /// Задаёт горизонтальную составляющую скорости, не трогая вертикальную:
        /// ею распоряжаются прыжок и гравитация.
        /// </summary>
        public static float3 WithHorizontalSpeed(float3 velocity, float3 direction, float speed)
        {
            float3 horizontal = direction * speed;

            return new float3(horizontal.x, velocity.y, horizontal.z);
        }

        /// <summary>Заменяет вертикальную скорость на стартовую скорость прыжка.</summary>
        public static float3 WithJumpSpeed(float3 velocity, float jumpSpeed)
        {
            return new float3(velocity.x, jumpSpeed, velocity.z);
        }

        /// <summary>
        /// Разгоняет вниз на один тик, не быстрее предельной скорости падения.
        /// </summary>
        /// <remarks>
        /// Шаг времени — константа тика, а не <c>Time.deltaTime</c>: иначе игрок с 30 кадрами
        /// и игрок с 240 живут в разной физике, а переигрывание тика перестаёт сходиться.
        /// </remarks>
        public static float3 Fall(float3 velocity, MovementSettings settings)
        {
            float fallSpeed = math.max(
                velocity.y + settings.Gravity * SimulationTime.TICK_DELTA,
                settings.TerminalFallSpeed);

            return new float3(velocity.x, fallSpeed, velocity.z);
        }

        /// <summary>
        /// Переносит коробку персонажа на накопленную скорость, не давая ей войти
        /// в твёрдые блоки.
        /// </summary>
        /// <remarks>
        /// <b>Подшаги обязательны.</b> При тике 30 Гц и терминальной скорости падения 50 м/с
        /// смещение за тик — 1.67 м, и без разбиения персонаж, спрыгнувший с горы, пролетает
        /// сквозь землю целиком: между двумя проверками пол просто не попадается.
        ///
        /// <b>Оси разрешаются по отдельности и в фиксированном порядке Y, X, Z.</b> Порядок
        /// влияет на результат, а инвариант 9 требует, чтобы переигрывание тика на клиенте
        /// дало то же самое. <c>Y</c> идёт первым, чтобы «встать на землю» произошло
        /// до горизонтального движения — иначе на склонах персонаж цепляется за ступеньки.
        ///
        /// Форма против сетки — <b>коробка</b>, а не капсула. Против регулярной сетки кубов
        /// капсула требует «ближайшей точки отрезка к коробке», разрешения проникновения
        /// и приоритета осей — заметно больше кода и краевых случаев на самом горячем пути
        /// симуляции при почти неразличимом результате.
        /// </remarks>
        public static void MoveThroughVoxels(
            IWorld world,
            MovementSettings settings,
            float halfWidth,
            float height,
            ref float3 position,
            ref float3 velocity)
        {
            int substeps = SubstepCountOf(velocity, settings);

            for (int substep = 0; substep < substeps; substep++)
            {
                float3 stepDelta = velocity * (SimulationTime.TICK_DELTA / substeps);

                MoveAlongAxis(world, AXIS_Y, stepDelta.y, halfWidth, height, ref position, ref velocity);
                MoveAlongAxis(world, AXIS_X, stepDelta.x, halfWidth, height, ref position, ref velocity);
                MoveAlongAxis(world, AXIS_Z, stepDelta.z, halfWidth, height, ref position, ref velocity);
            }
        }

        /// <summary>Есть ли смысл разворачиваться: направление короче порога считается отсутствующим.</summary>
        public static bool HasMoveDirection(float3 direction)
        {
            return math.lengthsq(direction) >= MovementConstants.MIN_DIRECTION_LENGTH_SQUARED;
        }

        /// <summary>
        /// Доворачивает в сторону движения на один тик. Так поворачиваются те, у кого нет
        /// взгляда, — мобы.
        /// </summary>
        /// <remarks>
        /// Поворот — часть симуляции, а не отображения: от него зависит, куда полетит атака
        /// и куда смотрит хитбокс, а значит, его обязан считать сервер и обязан воспроизводить
        /// клиент при переигрывании.
        ///
        /// Игроки поворачиваются иначе — по взгляду, см. <see cref="TurnedTowardsLook"/>.
        /// Двух правил не избежать: у монстра взгляда нет, а у игрока направление движения
        /// и направление взгляда — разные вещи, в этом весь смысл свободного прицела.
        /// </remarks>
        public static quaternion TurnedTowards(quaternion rotation, float3 direction, MovementSettings settings)
        {
            quaternion target = quaternion.LookRotationSafe(direction, math.up());
            float step = math.saturate(settings.TurnResponsiveness * SimulationTime.TICK_DELTA);

            return math.slerp(rotation, target, step);
        }

        /// <summary>
        /// Доворачивает корпус к углу взгляда на один тик.
        /// </summary>
        /// <remarks>
        /// Корпус смотрит туда, куда смотрит игрок, а не туда, куда идёт. Это условие боя:
        /// конус удара считается от поворота сущности, и отступать от монстра, продолжая
        /// на него смотреть, можно только так.
        ///
        /// Два числа задают поведение. <b>Мёртвая зона</b> — насколько взгляд может уйти
        /// в сторону, прежде чем корпус тронется: без неё корпус подкручивается от дрожания
        /// мыши, а персонаж семенит на месте. <b>Предел за тик</b> не даёт корпусу
        /// телепортироваться при рывке мыши на сто восемьдесят градусов.
        ///
        /// Функция без состояния, и это принципиально: предсказание переигрывает прошлые
        /// тики, а «я сейчас в процессе доворота» пришлось бы держать в компоненте и
        /// восстанавливать при откате. Отсюда следствие, которое надо знать: корпус
        /// останавливается, как только разница вошла в мёртвую зону, а не доворачивается
        /// до нуля. Значит после большого разворота корпус остаётся смотреть до мёртвой зоны
        /// в стороне от взгляда — за читаемость этой разницы отвечает поворот головы.
        ///
        /// Возвращается <b>чистый поворот вокруг Y</b>: наклоны корпуса — дело отображения,
        /// в симуляции у персонажа только курс.
        /// </remarks>
        public static quaternion TurnedTowardsLook(quaternion rotation, float lookYaw, MovementSettings settings)
        {
            float currentYaw = YawOf(rotation);
            float difference = WrappedAngle(lookYaw - currentYaw);
            float deadZone = math.radians(settings.TurnDeadZoneDegrees);

            if (math.abs(difference) <= deadZone)
                return rotation;

            float limit = math.radians(settings.MaxTurnDegreesPerTick);
            float step = math.clamp(difference, -limit, limit);

            return quaternion.RotateY(currentYaw + step);
        }

        /// <summary>Курс, на который смотрит поворот: угол вокруг Y в радианах.</summary>
        public static float YawOf(quaternion rotation)
        {
            float3 forward = math.mul(rotation, math.forward());

            return math.atan2(forward.x, forward.z);
        }

        /// <summary>Приводит угол к диапазону от минус пи до пи.</summary>
        /// <remarks>
        /// Считается остатком, а не через <c>atan2(sin, cos)</c>: результат тот же, а синуса
        /// с косинусом на горячем пути не нужно.
        /// </remarks>
        public static float WrappedAngle(float angle)
        {
            const float FULL_TURN = 2f * math.PI;

            float wrapped = math.fmod(angle + math.PI, FULL_TURN);

            if (wrapped < 0f)
                wrapped += FULL_TURN;

            return wrapped - math.PI;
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

        private static int SubstepCountOf(float3 velocity, MovementSettings settings)
        {
            float distance = math.length(velocity) * SimulationTime.TICK_DELTA;

            return math.max(1, (int)math.ceil(distance / settings.MaxSubstep));
        }

        private static void MoveAlongAxis(
            IWorld world,
            int axis,
            float amount,
            float halfWidth,
            float height,
            ref float3 position,
            ref float3 velocity)
        {
            if (amount == 0f)
                return;

            position[axis] += amount;

            if (VoxelBox.IsBlocked(world, position, halfWidth, height, out int3 blockMin, out int3 blockMax) == false)
                return;

            position[axis] = ResolvedCoordinateOf(axis, amount, halfWidth, height, blockMin, blockMax);
            velocity[axis] = 0f;
        }

        /// <summary>
        /// Возвращает координату, при которой коробка встаёт вплотную к грани блока.
        /// </summary>
        /// <remarks>
        /// Подшаг короче блока, поэтому проникновение не может быть глубже одного блока,
        /// а мешающий блок обязательно лежит в крайнем по направлению движения слое.
        /// На этом и стоит расчёт: слой известен, и возвращаться есть куда ровно на одну грань.
        /// </remarks>
        private static float ResolvedCoordinateOf(int axis, float amount, float halfWidth, float height, int3 blockMin, int3 blockMax)
        {
            if (axis == AXIS_Y)
            {
                if (amount > 0f)
                    return blockMax.y - height;

                return blockMin.y + 1;
            }

            if (amount > 0f)
                return blockMax[axis] - halfWidth;

            return blockMin[axis] + 1 + halfWidth;
        }
    }
}
