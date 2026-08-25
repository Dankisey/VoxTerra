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

        /// <summary>Период одной ноги: сколько проходит между двумя её постановками.</summary>
        public static float StepPeriodOf(CharacterAnimationSettings settings)
        {
            return 2f / math.max(settings.StepsPerSecond, math.EPSILON);
        }

        /// <summary>
        /// Длительность переноса в секундах: доля шагового периода.
        /// </summary>
        /// <remarks>
        /// От скорости не зависит — от неё зависит длина шага. Раньше было наоборот, и на бегу
        /// получалось семенение: частота росла, а шаг оставался коротким.
        /// </remarks>
        public static float SwingSecondsOf(CharacterAnimationSettings settings)
        {
            float slowest = settings.MaxSwingTicks * SimulationTime.TICK_DELTA;
            float fastest = settings.MinSwingTicks * SimulationTime.TICK_DELTA;

            return math.clamp(StepPeriodOf(settings) * settings.SwingShare, math.min(fastest, slowest), slowest);
        }

        /// <summary>
        /// Половина длины шага: на столько стопа уходит вперёд от дома при постановке
        /// и на столько же отстаёт, прежде чем шагнуть снова.
        /// </summary>
        /// <remarks>
        /// Выводится из частоты шагов и скорости: за время опоры тело проходит целый шаг,
        /// значит стопа обязана уйти на его половину вперёд и на половину назад. Сверху
        /// ограничена вылетом — у персонажа с короткими ногами шаг не может быть любой длины,
        /// и на большой скорости упор идёт именно в этот предел.
        /// </remarks>
        public static float HalfStepLengthOf(float speed, CharacterAnimationSettings settings)
        {
            float stanceSeconds = math.max(StepPeriodOf(settings) - SwingSecondsOf(settings), 0f);
            float half = stanceSeconds * speed * 0.5f;

            return math.clamp(half, settings.MinStepLength, settings.MaxStepReach);
        }

        /// <summary>
        /// Точка, в которую стопа поедет: дом, сдвинутый вперёд по скорости, обрезанный
        /// по вылету и по своей половине, и посаженный на опору уровня тела.
        /// </summary>
        /// <remarks>
        /// Сдвиг вперёд — это предсказание: пока нога летит, тело успевает уехать, и стопа,
        /// поставленная в текущий дом, окажется позади. Плюс половина шага сверху, чтобы стопа
        /// приземлялась впереди дома и уходила назад ровно на столько же — так получается
        /// симметричная походка, а не постоянное догоняние.
        ///
        /// <b>Опора ищется той же функцией, что и у дома.</b> Раньше цель искала её сама,
        /// без оглядки на уровень тела, и стопа уезжала на блок вниз, стоя рядом с телом,
        /// которое опирается на блок выше. Оттуда же приходило дёрганье вверх-вниз: дом тянул
        /// на верхний блок, цель — на нижний.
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
                lead += horizontal / speed * HalfStepLengthOf(speed, settings);

            float3 target = home + lead;

            target = ClampedToReach(target, home, settings.MaxStepReach);
            target = ClampedToOwnSide(target, root, rotation, sideSign, settings);
            target.y = SupportedGroundOf(world, root, target, settings) + ankleHeight;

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
        /// Опора под точкой, привязанная к опоре под телом.
        /// </summary>
        /// <remarks>
        /// Три правила в одной функции, и все три — из приёмки. Стопа не уходит ниже опоры
        /// тела дальше предела: персонаж, стоящий на краю блока, обеими стопами стоит
        /// на этом же блоке, а не садится в шпагат. Стопа не поднимается выше опоры тела
        /// дальше предела: иначе щуп находит потолок и нога уезжает на уровень головы.
        /// И если опоры под точкой нет вовсе — берётся уровень тела: там опора есть заведомо.
        ///
        /// Опору под телом ищем щупом почти без взгляда вверх — тело стоит ступнями ровно
        /// на ней.
        /// </remarks>
        public static float SupportedGroundOf(IWorld world, float3 root, float3 point, CharacterAnimationSettings settings)
        {
            bool hasRootGround = TryFindGround(world, root, settings.GroundProbeUp, settings.GroundProbeDown, out float rootGround);
            bool hasGround = TryFindGround(world, point, settings.GroundProbeUp, settings.GroundProbeDown, out float ground);

            if (hasRootGround == false)
                return hasGround ? ground : point.y;

            if (hasGround == false)
                return rootGround;

            return math.clamp(ground, rootGround - settings.MaxFootGroundDrop, rootGround + settings.MaxFootRise);
        }

        /// <summary>Есть ли под телом опора: по ней решается, летит персонаж или стоит.</summary>
        /// <remarks>
        /// Проверяется под телом, а не под стопами: у стоп опора теперь есть всегда — им её
        /// выдаёт <see cref="SupportedGroundOf"/> по уровню тела.
        /// </remarks>
        public static bool HasGroundUnder(IWorld world, float3 root, CharacterAnimationSettings settings)
        {
            return TryFindGround(world, root, settings.GroundProbeUp, settings.GroundProbeDown, out float _);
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
