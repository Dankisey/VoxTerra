using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Арифметика постановки стоп: поиск опоры, цель шага, дуга, границы половин
    /// и сглаживание.
    /// </summary>
    /// <remarks>
    /// Чистые функции без состояния и без Unity-объектов — состояние держит
    /// <see cref="FootPlacement"/>. Разделение не ради красоты: именно эти функции проверяются
    /// тестами без сцены, а на «нога встала в блок» или «стопы сложились в линию» глазами
    /// в редакторе можно смотреть неделю и не поймать.
    ///
    /// Тригонометрия и <c>sin</c> здесь допустимы: запрет на них касается генерации мира,
    /// где нужна побитовая идентичность между машинами. Шагатель ничего не решает в игре —
    /// он рисует.
    /// </remarks>
    public static class FootStepper
    {
        /// <summary>Сколько шагов делает выдавливание стопы из твёрдого блока.</summary>
        private const int PUSH_OUT_STEPS = 4;

        /// <summary>
        /// Ищет верхнюю грань ближайшей опоры под точкой.
        /// </summary>
        /// <remarks>
        /// Щуп идёт сверху вниз и останавливается на первом твёрдом блоке: так стопа встаёт
        /// на ступеньку, а не проваливается к её подножию. Не нашлось ничего в отведённом
        /// диапазоне — персонаж в воздухе, и стопам полагается другое поведение.
        /// </remarks>
        public static bool TryFindGround(IWorld world, float3 point, float probeUp, float probeDown, out float groundHeight)
        {
            int column = (int)math.floor(point.x);
            int depth = (int)math.floor(point.z);
            int top = (int)math.floor(point.y + probeUp);
            int bottom = (int)math.floor(point.y - probeDown);

            for (int y = top; y >= bottom; y--)
            {
                if (world.IsSolid(new int3(column, y, depth)) == false)
                    continue;

                groundHeight = y + 1;

                return true;
            }

            groundHeight = point.y;

            return false;
        }

        /// <summary>
        /// Длительность переноса в секундах: чем быстрее тело, тем короче перенос.
        /// </summary>
        /// <remarks>
        /// <b>Это не украшение, а условие работоспособности.</b> При фиксированном переносе
        /// каденс на бегу требуется быстрее, чем перенос успевает закончиться: нога,
        /// ожидающая своей очереди, отстаёт от тела на метр и больше. Ровно это и выглядело
        /// как «ноги уезжают от тела, то опаздывают, то перегоняют».
        ///
        /// Время считается как «сколько тело идёт до порога шага», ограниченное сверху
        /// длительностью медленного шага и снизу — здравым минимумом.
        /// </remarks>
        public static float SwingSecondsOf(float speed, CharacterAnimationSettings settings)
        {
            float slowest = settings.MaxSwingTicks * SimulationTime.TICK_DELTA;
            float fastest = settings.MinSwingTicks * SimulationTime.TICK_DELTA;

            if (speed <= math.EPSILON)
                return slowest;

            return math.clamp(settings.StepThreshold / speed, math.min(fastest, slowest), slowest);
        }

        /// <summary>
        /// Точка, в которую стопа поедет: дом, сдвинутый вперёд по скорости, обрезанный
        /// по вылету и по своей половине, и посаженный на найденную опору.
        /// </summary>
        /// <remarks>
        /// Сдвиг вперёд — это предсказание: пока нога летит, тело успевает уехать, и стопа,
        /// поставленная в текущий дом, окажется позади. Плюс половина порога сверху, чтобы
        /// стопа приземлялась впереди дома и уходила назад ровно до порога — так получается
        /// симметричная походка, а не постоянное догоняние.
        /// </remarks>
        public static float3 StepTargetOf(
            IWorld world,
            float3 home,
            float3 velocity,
            float3 root,
            quaternion rotation,
            float sideSign,
            float ankleHeight,
            float swingSeconds,
            CharacterAnimationSettings settings)
        {
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float speed = math.length(horizontal);
            float3 lead = horizontal * (swingSeconds * settings.StepLeadShare);

            if (speed > math.EPSILON)
                lead += horizontal / speed * (settings.StepThreshold * 0.5f);

            float3 target = home + lead;

            target = ClampedToReach(target, home, settings.MaxStepReach);
            target = ClampedToOwnSide(target, root, rotation, sideSign, settings);

            if (TryFindGround(world, target, settings.GroundProbeUp, settings.GroundProbeDown, out float groundHeight))
                target.y = groundHeight + ankleHeight;
            else
                target.y = home.y;

            return PushedOutOfSolids(world, target, home);
        }

        /// <summary>
        /// Держит стопу в её половине под телом и не даёт увести её слишком широко.
        /// </summary>
        /// <remarks>
        /// Каждой стопе отведена своя половина, разделённая средней линией тела. Без этой
        /// границы стопы при развороте сходятся к средней линии и складываются в одну прямую:
        /// друг на друга не залезают, но выглядит это сломанно.
        ///
        /// Считается в осях тела, а не мира: половина определена относительно курса корпуса,
        /// и в мировых осях её пришлось бы поворачивать вручную.
        /// </remarks>
        public static float3 ClampedToOwnSide(
            float3 target,
            float3 root,
            quaternion rotation,
            float sideSign,
            CharacterAnimationSettings settings)
        {
            quaternion inverse = math.inverse(rotation);
            float3 local = math.mul(inverse, target - root);

            float side = local.x * sideSign;
            side = math.clamp(side, settings.MinFootSeparation, settings.MaxFootSideways);
            local.x = side * sideSign;

            return root + math.mul(rotation, local);
        }

        /// <summary>Обрезает цель по предельному вылету от дома, не трогая высоту.</summary>
        public static float3 ClampedToReach(float3 target, float3 home, float maxReach)
        {
            float3 offset = new float3(target.x - home.x, 0f, target.z - home.z);
            float distance = math.length(offset);

            if (distance <= maxReach || distance <= math.EPSILON)
                return target;

            offset = offset / distance * maxReach;

            return new float3(home.x + offset.x, target.y, home.z + offset.z);
        }

        /// <summary>
        /// Дом стопы, подтянутый к телу так, чтобы опора под ним была на уровне опоры
        /// под телом.
        /// </summary>
        /// <remarks>
        /// Персонаж, стоящий на краю блока, обеими стопами стоит на этом же блоке. Без этой
        /// подтяжки дом стопы, вынесенный в сторону, находит опору уступом ниже, и персонаж
        /// садится в шпагат — на склоне это происходит на каждом шагу, потому что соседние
        /// колонки рельефа отличаются на блок.
        ///
        /// Подтяжка идёт шагами к телу и останавливается на первой пробе, чья опора не ниже
        /// предела. Не нашлось ни одной — берём колонку под телом: там опора есть заведомо,
        /// персонаж на ней стоит.
        /// </remarks>
        public static float3 SupportedHomeOf(
            IWorld world,
            float3 root,
            float3 home,
            float ankleHeight,
            CharacterAnimationSettings settings,
            out bool hasGround)
        {
            bool hasRootGround = TryFindGround(world, root, settings.GroundProbeUp, settings.GroundProbeDown, out float rootGround);

            hasGround = TryFindGround(world, home, settings.GroundProbeUp, settings.GroundProbeDown, out float homeGround);

            if (hasRootGround == false)
            {
                home.y = hasGround ? homeGround + ankleHeight : root.y + ankleHeight;

                return home;
            }

            if (hasGround && rootGround - homeGround <= settings.MaxFootGroundDrop)
            {
                home.y = homeGround + ankleHeight;

                return home;
            }

            for (int step = 1; step <= PUSH_OUT_STEPS; step++)
            {
                float3 pulled = math.lerp(home, new float3(root.x, home.y, root.z), step / (float)PUSH_OUT_STEPS);

                if (TryFindGround(world, pulled, settings.GroundProbeUp, settings.GroundProbeDown, out float pulledGround) == false)
                    continue;

                if (rootGround - pulledGround > settings.MaxFootGroundDrop)
                    continue;

                pulled.y = pulledGround + ankleHeight;
                hasGround = true;

                return pulled;
            }

            hasGround = true;

            return new float3(root.x, rootGround + ankleHeight, root.z);
        }

        /// <summary>
        /// Не даёт точке уйти от тела дальше предела, сохраняя направление.
        /// </summary>
        /// <remarks>
        /// Нужно в воздухе: при отрыве стопы остаются там, где стояли, а тело уходит вверх,
        /// и ноги растягиваются за ним. Сглаживание тут не помогает — оно сглаживает путь,
        /// а не длину.
        /// </remarks>
        public static float3 ClampedToBody(float3 point, float3 root, float maxDistance)
        {
            float3 offset = point - root;
            float distance = math.length(offset);

            if (distance <= maxDistance || distance <= math.EPSILON)
                return point;

            return root + offset / distance * maxDistance;
        }

        /// <summary>Точка стопы в середине переноса: прямая от старой точки к новой плюс дуга.</summary>
        public static float3 SwingPositionOf(float3 from, float3 to, float phase, float arcHeight)
        {
            float clamped = math.saturate(phase);
            float3 position = math.lerp(from, to, clamped);

            position.y += math.sin(clamped * math.PI) * arcHeight;

            return position;
        }

        /// <summary>
        /// Догоняет желаемую точку экспоненциально, независимо от частоты кадров.
        /// </summary>
        /// <remarks>
        /// Этим сглаживанием живут воздух и приземление — режимы, в которых стопа раньше
        /// телепортировалась: к телу при отрыве и к полу при касании. Опорной стопы это
        /// не касается вовсе: сглаженная опорная стопа — это и есть проскальзывание.
        /// </remarks>
        public static float3 SmoothedTowards(float3 current, float3 desired, float deltaTime, float timeConstant)
        {
            if (timeConstant <= math.EPSILON)
                return desired;

            float share = 1f - math.exp(-deltaTime / timeConstant);

            return math.lerp(current, desired, share);
        }

        /// <summary>Тот же догон для угла: сглаживает по короткой дуге.</summary>
        public static float SmoothedAngleTowards(float current, float desired, float deltaTime, float timeConstant)
        {
            float difference = WrappedAngle(desired - current);

            if (timeConstant <= math.EPSILON)
                return current + difference;

            return current + difference * (1f - math.exp(-deltaTime / timeConstant));
        }

        /// <summary>Приводит угол к диапазону от минус пи до пи.</summary>
        public static float WrappedAngle(float angle)
        {
            const float FULL_TURN = 2f * math.PI;

            float wrapped = math.fmod(angle + math.PI, FULL_TURN);

            if (wrapped < 0f)
                wrapped += FULL_TURN;

            return wrapped - math.PI;
        }

        /// <summary>
        /// Выдавливает точку из твёрдого блока в сторону тела.
        /// </summary>
        /// <remarks>
        /// Габарит модели шире коробки столкновений по построению — кисти и стопы обязаны
        /// выходить за неё, иначе шаг не читается. Значит эффектор может оказаться в стене
        /// там, где само тело проходит. Подтягивание к телу решает это без исключений
        /// в симуляции: в проёме шириной в блок персонаж сам прижимает конечности.
        /// </remarks>
        public static float3 PushedOutOfSolids(IWorld world, float3 point, float3 towardsBody)
        {
            if (IsInsideSolid(world, point) == false)
                return point;

            for (int step = 1; step <= PUSH_OUT_STEPS; step++)
            {
                float3 pulled = math.lerp(point, towardsBody, step / (float)PUSH_OUT_STEPS);

                if (IsInsideSolid(world, pulled) == false)
                    return pulled;
            }

            return towardsBody;
        }

        private static bool IsInsideSolid(IWorld world, float3 point)
        {
            return world.IsSolid(new int3(
                (int)math.floor(point.x),
                (int)math.floor(point.y),
                (int)math.floor(point.z)));
        }
    }
}
