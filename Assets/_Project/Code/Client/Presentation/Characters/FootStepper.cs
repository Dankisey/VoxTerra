using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Арифметика постановки стоп: опора, вылет, период, цель шага, дуга, ограничения и сглаживание.</summary>
    /// <remarks>
    /// Чистые функции без состояния — состояние держит <see cref="FootPlacement"/>, — чтобы их проверяли
    /// тесты без сцены. Тригонометрия допустима: шагатель рисует и ничего не решает в игре. Все пределы
    /// выводятся из пропорций, настройки задают только доли. Причины — в <c>locomotion-debug-log.md</c>.
    /// </remarks>
    public static class FootStepper
    {
        /// <summary>Сколько шагов делает выдавливание стопы из твёрдого блока.</summary>
        private const int PUSH_OUT_STEPS = 4;

        /// <summary>Допуск, с которым длина шага считается упёршейся в предел вылета: последний бит мантиссы гуляет.</summary>
        private const float REACH_LIMIT_TOLERANCE = 0.999f;

        /// <summary>За период ноги встают две стопы: частота шагов — на двоих, период — одной ноги.</summary>
        private const float STEPS_PER_PERIOD = 2f;

        /// <summary>Опора — это полный шаг тела: полшага стопа впереди дома и полшага позади.</summary>
        private const float HALVES_PER_STEP = 2f;

        private const float HALF = 0.5f;

        /// <summary>Насколько опора может быть выше заданного подъёма: стопа на грани блока стоит на ней с ошибкой float.</summary>
        private const float GROUND_HEIGHT_TOLERANCE = 0.05f;
        private const float WHOLE = 1f;
        private const float LEADING_FOOT_BACK = -1f;
        private const float TRAILING_FOOT_FORWARD = 1f;
        private const float POSITIVE_SIDE = 1f;
        private const float NEGATIVE_SIDE = -1f;
        private const float FULL_TURN = 2f * math.PI;
        private const float TURNS_PER_ANGULAR_PERIOD = 2f;

        private static readonly float3 Ahead = new float3(0f, 0f, 1f);

        /// <summary>Ищет верхнюю грань ближайшей опоры под точкой, сверху вниз — так стопа встаёт на ступеньку.</summary>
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
        /// Опора, на которую можно встать: твёрдый блок со свободным блоком над ним, и её верх не выше
        /// <paramref name="probeUp"/> над точкой. Для пояса зверя, ищущего уровень тела.
        /// </summary>
        /// <remarks>
        /// <see cref="TryFindGround"/> берёт первый твёрдый блок сверху: у стены, где начало поиска уже в стене,
        /// «полом» становился верх стены в 2 блока или грань блока в толще стены в 3, и зверь закидывал туда пояс
        /// с лапами (отзыв КП3 2026-10-05). Сама <see cref="TryFindGround"/> остаётся прежней: на неё опираются стопы
        /// и проверки, начинающие поиск от бедра.
        /// </remarks>
        public static bool TryFindStandableGround(IWorld world, float3 point, float probeUp, float probeDown, out float groundHeight)
        {
            int column = (int)math.floor(point.x);
            int depth = (int)math.floor(point.z);
            int top = (int)math.floor(point.y + probeUp);
            int bottom = (int)math.floor(point.y - probeDown);
            float highestGround = point.y + probeUp + GROUND_HEIGHT_TOLERANCE;
            bool isFreeAbove = world.IsSolid(new int3(column, top + 1, depth)) == false;

            for (int y = top; y >= bottom; y--)
            {
                bool isSolid = world.IsSolid(new int3(column, y, depth));
                bool isSurface = isSolid && isFreeAbove && y + 1 <= highestGround;
                isFreeAbove = isSolid == false;

                if (isSurface == false)
                    continue;

                groundHeight = y + 1;

                return true;
            }

            groundHeight = point.y;

            return false;
        }

        /// <summary>Наибольший вылет стопы вперёд от её дома.</summary>
        /// <remarks>Из длины ноги вычитаются перепад высоты и полуширина стойки — оба уже заняты.</remarks>
        public static float MaxStepReachOf(in CharacterProportions body)
        {
            float3 home = new float3(body.StanceHalfWidth, 0f, 0f);

            return MaxStepReachOf(body, home, Ahead);
        }

        /// <summary>Наибольший вылет стопы от её дома в заданном направлении, в осях тела.</summary>
        /// <remarks>
        /// Вбок наружу нога достаёт меньше, чем вперёд, а внутрь — больше: дом уже отведён вбок. Так устроен
        /// приставной шаг. Считается пересечение луча из дома с горизонтальной проекцией шара достижимости:
        /// <c>|дом + t·направление| = горизонтальныйВылет</c>.
        /// </remarks>
        public static float MaxStepReachOf(in CharacterProportions body, float3 homeOffset, float3 direction)
        {
            float drop = body.LegDrop;
            float horizontal = math.sqrt(math.max(body.LegReach * body.LegReach - drop * drop, 0f));

            float3 flatHome = new float3(homeOffset.x, 0f, homeOffset.z);
            float3 flatDirection = new float3(direction.x, 0f, direction.z);
            float length = math.length(flatDirection);

            if (length <= math.EPSILON)
                return 0f;

            flatDirection /= length;

            float along = math.dot(flatHome, flatDirection);
            float slack = horizontal * horizontal - math.lengthsq(flatHome);

            return math.max(-along + math.sqrt(math.max(along * along + slack, 0f)), 0f);
        }

        /// <summary>Период одной ноги: сколько проходит между двумя её постановками.</summary>
        /// <remarks>
        /// Частота выводится из скорости: длину шага задаёт анатомия. Вылет тратится только на опоре — в переносе
        /// стопа в воздухе, — и уравнение решается точно тремя случаями: доля переноса между границами в тиках
        /// или упёрлась в одну из них. Приближение оставляло шаг на полпроцента ниже предела, а на этом сравнении
        /// стоит <see cref="IsGaitAtReachLimit"/>. Доля переноса приходит параметром: она принадлежит походке.
        /// </remarks>
        public static float StepPeriodOf(float speed, in CharacterProportions body, float swingShare, CharacterAnimationSettings settings)
        {
            LegAnimationSettings legs = settings.Legs;
            float fastest = STEPS_PER_PERIOD / math.max(legs.MaxStepsPerSecond, math.EPSILON);
            float slowest = STEPS_PER_PERIOD / math.max(legs.MinStepsPerSecond, math.EPSILON);

            if (speed <= math.EPSILON)
                return slowest;

            float stance = HALVES_PER_STEP * UsableStepReachOf(MaxStepReachOf(body), settings) / speed;
            float longestSwing = legs.MaxSwingTicks * SimulationTime.TICK_DELTA;
            float shortestSwing = math.min(legs.MinSwingTicks * SimulationTime.TICK_DELTA, longestSwing);
            float unbounded = stance / math.max(WHOLE - swingShare, math.EPSILON);
            float swing = math.clamp(unbounded * swingShare, shortestSwing, longestSwing);

            return math.clamp(stance + swing, fastest, slowest);
        }

        /// <summary>Период общей фазы с учётом и линейного движения, и разворота корпуса.</summary>
        /// <remarks>
        /// На месте линейный период самый медленный, и при быстром развороте соседняя стопа успевала оказаться
        /// за спиной. Угловой период даёт каждой стопе один предел разворота между отрывами.
        /// </remarks>
        public static float GaitPeriodOf(
            float speed,
            float turnRate,
            in CharacterProportions body,
            float swingShare,
            CharacterAnimationSettings settings
        )
        {
            float linearPeriod = StepPeriodOf(speed, body, swingShare, settings);
            float angularSpeed = math.abs(turnRate);

            if (angularSpeed <= math.EPSILON)
                return linearPeriod;

            float fastest = STEPS_PER_PERIOD / math.max(settings.Legs.MaxStepsPerSecond, math.EPSILON);
            float angularPeriod = TURNS_PER_ANGULAR_PERIOD * math.radians(settings.Legs.MaxFootYawDrift) / angularSpeed;

            return math.max(math.min(linearPeriod, angularPeriod), fastest);
        }

        /// <summary>Длительность переноса в секундах: доля шагового периода в пределах тиков.</summary>
        public static float SwingSecondsOf(float speed, in CharacterProportions body, float swingShare, CharacterAnimationSettings settings)
        {
            float period = StepPeriodOf(speed, body, swingShare, settings);

            return SwingSecondsForPeriod(period, swingShare, settings);
        }

        /// <summary>Длительность переноса для уже выбранного линейного или углового периода.</summary>
        public static float SwingSecondsForPeriod(float period, float swingShare, CharacterAnimationSettings settings)
        {
            float slowest = settings.Legs.MaxSwingTicks * SimulationTime.TICK_DELTA;
            float fastest = settings.Legs.MinSwingTicks * SimulationTime.TICK_DELTA;

            return math.clamp(period * swingShare, math.min(fastest, slowest), slowest);
        }

        /// <summary>Половина длины шага: на столько стопа встаёт впереди дома и отстаёт перед следующим шагом.</summary>
        public static float HalfStepLengthOf(float speed, in CharacterProportions body, float swingShare, CharacterAnimationSettings settings)
        {
            return HalfStepLengthOf(speed, MaxStepReachOf(body), body, swingShare, settings);
        }

        /// <summary>Та же половина шага с уже посчитанным пределом вылета в нужную сторону.</summary>
        /// <remarks>Сверху обрезается вылетом ноги — именно он держит стопу у тела, а не настройка.</remarks>
        public static float HalfStepLengthOf(
            float speed,
            float maxReach,
            in CharacterProportions body,
            float swingShare,
            CharacterAnimationSettings settings
        )
        {
            float period = StepPeriodOf(speed, body, swingShare, settings);
            float stanceSeconds = math.max(period - SwingSecondsOf(speed, body, swingShare, settings), 0f);
            float usable = UsableStepReachOf(maxReach, settings);

            return math.clamp(stanceSeconds * speed * HALF, math.min(settings.Legs.MinStepLength, usable), usable);
        }

        /// <summary>Часть вылета, которую занимает походка.</summary>
        /// <remarks>Без запаса стопа на отрыве висела на пределе, любое ожидание выносило её за длину ноги, и она скользила.</remarks>
        public static float UsableStepReachOf(float maxReach, CharacterAnimationSettings settings)
        {
            return maxReach * settings.Legs.StepReachUseShare;
        }

        /// <summary>Предел вылета для шага из этого дома в сторону движения.</summary>
        public static float StepReachOf(
            float3 home,
            float3 velocity,
            float3 root,
            quaternion rotation,
            in CharacterProportions body
        )
        {
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);

            if (math.length(horizontal) <= math.EPSILON)
                return MaxStepReachOf(body);

            quaternion inverse = math.inverse(rotation);

            return MaxStepReachOf(body, math.mul(inverse, home - root), math.mul(inverse, horizontal));
        }

        /// <summary>Куда стопа поедет: дом, сдвинутый вперёд по скорости, обрезанный вылетом и соседкой, на опоре уровня тела.</summary>
        /// <remarks>
        /// Сдвиг вперёд — предсказание: за перенос тело уедет. Плюс полшага, чтобы стопа вставала впереди дома
        /// и уходила назад на столько же; длина полушага приходит параметром — её задаёт темп, который знает
        /// вызывающий. Вылет и границы обрезаются от дома и тела в конце переноса, а не
        /// нынешних: от нынешних клемп срабатывал на каждом шаге. У бокового и быстрого диагонального движения
        /// своя раскладка — см. <see cref="SidewaysTargetOf"/> и <see cref="CappedDiagonalTargetOf"/>; какая из них, решает вызывающий.
        /// </remarks>
        public static float3 StepTargetOf(
            IWorld world,
            float3 home,
            float3 velocity,
            float3 root,
            quaternion rotation,
            float3 otherFoot,
            float sideSign,
            bool isGrounded,
            in CharacterProportions body,
            float swingSeconds,
            float halfStep,
            in StepLayout layout,
            CharacterAnimationSettings settings
        )
        {
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float speed = math.length(horizontal);
            float reach = StepReachOf(home, velocity, root, rotation, body);
            float3 lead = horizontal * (swingSeconds * settings.Legs.StepLeadShare);

            if (speed > math.EPSILON)
                lead += horizontal / speed * halfStep;

            float3 target = home + lead;
            float3 futureHome = home + horizontal * swingSeconds;
            float3 futureRoot = root + horizontal * swingSeconds;

            if (layout.IsCappedDiagonal)
                target = CappedDiagonalTargetOf(horizontal, speed, futureRoot, rotation, sideSign, body);

            target = ClampedToReach(target, futureHome, reach);

            if (layout.IsSideways)
                target = SidewaysTargetOf(target, horizontal, futureRoot, rotation, sideSign, layout.IsAtReachLimit, body);
            else if (layout.IsCappedDiagonal == false)
                target = ClampedBesideOther(target, otherFoot, futureRoot, rotation, sideSign, body);

            target.y = SupportedGroundOf(world, root, target, isGrounded, settings) + body.AnkleHeight;

            return PushedOutOfSolids(world, target, home);
        }

        /// <summary>Идёт ли видимое тело преимущественно поперёк собственного курса.</summary>
        public static bool IsSidewaysMovement(float3 velocity, quaternion rotation)
        {
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float3 local = math.mul(math.inverse(rotation), horizontal);

            return math.abs(local.x) > math.abs(local.z);
        }

        /// <summary>Работает ли походка на пределе вылета ноги: шаг такой длинный, какой нога вообще позволяет.</summary>
        /// <remarks>
        /// Спрашивать надо про вылет, а не про потолок частоты: после починки периода потолок на беге не
        /// срабатывает, а нога по-прежнему вытянута. На этом стоят обе широкие раскладки — боковая и диагональная.
        /// </remarks>
        public static bool IsGaitAtReachLimit(
            float speed,
            in CharacterProportions body,
            float swingShare,
            CharacterAnimationSettings settings
        )
        {
            float usable = UsableStepReachOf(MaxStepReachOf(body), settings);

            return HalfStepLengthOf(speed, body, swingShare, settings) >= usable * REACH_LIMIT_TOLERANCE;
        }

        /// <summary>Есть ли у движения заметные составляющие и вдоль, и поперёк корпуса.</summary>
        public static bool IsDiagonalMovement(float3 velocity, quaternion rotation)
        {
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float3 local = math.abs(math.mul(math.inverse(rotation), horizontal));

            return local.x > math.EPSILON && local.z > math.EPSILON;
        }

        /// <summary>Не даёт стопе заступить за соседку и уйти слишком широко в сторону.</summary>
        /// <remarks>
        /// Граница по второй стопе, а не по средней линии: иначе при ходьбе боком отставшая нога не могла
        /// догнать тело. Пола на своей половине нет намеренно — он и возвращал запрет. В осях тела.
        /// </remarks>
        public static float3 ClampedBesideOther(
            float3 target,
            float3 otherFoot,
            float3 root,
            quaternion rotation,
            float sideSign,
            in CharacterProportions body
        )
        {
            quaternion inverse = math.inverse(rotation);
            float3 local = math.mul(inverse, target - root);
            float otherSide = math.mul(inverse, otherFoot - root).x * sideSign;
            float nearest = otherSide + body.MinFootSeparation;
            float side = math.clamp(local.x * sideSign, math.min(nearest, body.MaxFootSideways), body.MaxFootSideways);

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

        /// <summary>Опора под точкой, привязанная к опоре под телом.</summary>
        /// <remarks>
        /// Стопа не уходит ниже опоры тела дальше предела (иначе шпагат с края блока) и не поднимается выше
        /// (иначе щуп находит потолок). На земле опора тела — <c>root.y</c> от симуляции, а не щуп: коробка
        /// шире колонки центра, и щуп находил блок ниже. Нет опоры и под телом — уровень тела, а не точки.
        /// </remarks>
        public static float SupportedGroundOf(
            IWorld world,
            float3 root,
            float3 point,
            bool isGrounded,
            CharacterAnimationSettings settings
        )
        {
            LegAnimationSettings legs = settings.Legs;
            bool hasRootGround = isGrounded || TryFindGround(world, root, legs.GroundProbeUp, legs.GroundProbeDown, out _);
            float rootGround = isGrounded ? root.y : GroundOrDefault(world, root, root.y, settings);
            bool hasGround = TryFindGround(world, point, legs.GroundProbeUp, legs.GroundProbeDown, out float ground);

            if (hasRootGround == false)
                return hasGround ? ground : root.y;

            if (hasGround == false)
                return rootGround;

            return math.clamp(ground, rootGround - legs.MaxFootGroundDrop, rootGround + legs.MaxFootRise);
        }

        /// <summary>Есть ли под телом опора: запасной признак земли, когда флага симуляции нет.</summary>
        public static bool HasGroundUnder(IWorld world, float3 root, CharacterAnimationSettings settings)
        {
            return TryFindGround(world, root, settings.Legs.GroundProbeUp, settings.Legs.GroundProbeDown, out float _);
        }

        /// <summary>Не даёт точке уйти от сустава дальше вылета, сохраняя направление: достижимое множество — шар.</summary>
        public static float3 ClampedToJoint(float3 point, float3 joint, float maxDistance)
        {
            float3 offset = point - joint;
            float distance = math.length(offset);

            if (distance <= maxDistance || distance <= math.EPSILON)
                return point;

            return joint + offset / distance * maxDistance;
        }

        /// <summary>Опускает точку под сустав: правило пользователя — ноги всегда ниже тела, безусловно и последним.</summary>
        public static float3 BelowJoint(float3 point, float jointHeight, float clearance)
        {
            point.y = math.min(point.y, jointHeight - clearance);

            return point;
        }

        /// <summary>Держит точку в пределах длины ноги и больше ничего не требует.</summary>
        /// <remarks>Для авторской стопы действия: «ниже таза» — правило ходьбы, а колено выше таза в пинке — нормальная фаза.</remarks>
        public static float3 WithinJointReach(float3 point, float3 joint, float reach)
        {
            float3 offset = point - joint;
            float distance = math.length(offset);

            if (distance <= reach || distance <= math.EPSILON)
                return point;

            return joint + offset * (reach / distance);
        }

        /// <summary>Загоняет стопу в достижимое от таза множество: ниже на зазор, не дальше вылета, с шириной стойки.</summary>
        /// <remarks>
        /// Три ограничения разом, иначе каждое ломало бы предыдущее. Перепад сверху ограничен так, чтобы на
        /// полуширину стойки бюджета хватало всегда: при равномерном сжатии стопы сходились под тазом на взлёте.
        /// Горизонталь ужимается целиком и пропорционально: по осям поочерёдно последний сантиметр поперечного
        /// ухода сдвигал стопу вперёд на семь, и опорная нога на стрейфе скользила. Это ограничения решателя IK,
        /// только явно и без гнутья невидимых костей.
        /// </remarks>
        public static float3 ConstrainedToJoint(
            float3 point,
            float3 joint,
            quaternion rotation,
            float reach,
            float clearance,
            float lateralFloor
        )
        {
            float safeFloor = math.min(lateralFloor, reach);
            float maxDrop = math.sqrt(math.max(reach * reach - safeFloor * safeFloor, 0f));
            float safeClearance = math.min(clearance, maxDrop);

            point.y = math.clamp(point.y, joint.y - maxDrop, joint.y - safeClearance);

            float drop = joint.y - point.y;
            float horizontal = math.sqrt(math.max(reach * reach - drop * drop, 0f));
            float3 local = math.mul(math.inverse(rotation), point - joint);
            float2 flat = new float2(local.x, local.z);
            float length = math.length(flat);

            if (length > horizontal && length > math.EPSILON)
                flat *= horizontal / length;

            return joint + math.mul(rotation, new float3(flat.x, local.y, flat.y));
        }

        /// <summary>Точка стопы в переносе: прямая от старой точки к новой плюс дуга.</summary>
        public static float3 SwingPositionOf(float3 from, float3 to, float phase, float arcHeight)
        {
            float clamped = math.saturate(phase);
            float3 position = math.lerp(from, to, clamped);

            position.y += math.sin(clamped * math.PI) * arcHeight;

            return position;
        }

        /// <summary>Точка переноса на уступ: прямо вверх до высоты над кромкой, затем к цели — с постоянной скоростью по ломаной.</summary>
        /// <param name="clearance">Насколько стопа проходит выше верха уступа, в метрах.</param>
        public static float3 LedgeSwingPositionOf(float3 from, float3 to, float phase, float clearance)
        {
            float3 over = new float3(from.x, math.max(from.y, to.y) + clearance, from.z);
            float rise = math.distance(from, over);
            float across = math.distance(over, to);
            float travelled = math.saturate(phase) * (rise + across);

            if (travelled <= rise && rise > math.EPSILON)
                return math.lerp(from, over, travelled / rise);

            float acrossShare = across > math.EPSILON ? (travelled - rise) / across : WHOLE;

            return math.lerp(over, to, math.saturate(acrossShare));
        }

        /// <summary>Догоняет желаемую точку экспоненциально, независимо от частоты кадров.</summary>
        /// <remarks>Воздух и приземление. Опорную стопу не сглаживать: сглаженная опорная — это и есть проскальзывание.</remarks>
        public static float3 SmoothedTowards(float3 current, float3 desired, float deltaTime, float timeConstant)
        {
            if (timeConstant <= math.EPSILON)
                return desired;

            float share = WHOLE - math.exp(-deltaTime / timeConstant);

            return math.lerp(current, desired, share);
        }

        public static float SmoothedScalar(float current, float desired, float deltaTime, float timeConstant)
        {
            if (timeConstant <= math.EPSILON)
                return desired;

            return math.lerp(current, desired, WHOLE - math.exp(-deltaTime / timeConstant));
        }

        /// <summary>Тот же догон для угла — по короткой дуге.</summary>
        public static float SmoothedAngleTowards(float current, float desired, float deltaTime, float timeConstant)
        {
            float difference = WrappedAngle(desired - current);

            if (timeConstant <= math.EPSILON)
                return current + difference;

            return current + difference * (WHOLE - math.exp(-deltaTime / timeConstant));
        }

        /// <summary>Приводит угол к диапазону от минус пи до пи.</summary>
        public static float WrappedAngle(float angle)
        {
            float wrapped = math.fmod(angle + math.PI, FULL_TURN);

            if (wrapped < 0f)
                wrapped += FULL_TURN;

            return wrapped - math.PI;
        }

        /// <summary>Выдавливает точку из твёрдого блока в сторону тела.</summary>
        /// <remarks>Модель шире коробки по построению, и стопа может оказаться в стене там, где тело проходит.</remarks>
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

        /// <summary>Цель быстрого диагонального шага: пара симметрична относительно направления движения.</summary>
        /// <remarks>
        /// Половина разведения резервируется поперёк траектории сразу, и финальной страховке не приходится
        /// двигать поставленную стопу. Ось ведёт к ЛЕВОЙ стопе: у <c>cross(direction, up)</c> знак меняется
        /// с продольной составляющей, и на задних диагоналях цели менялись местами.
        /// </remarks>
        private static float3 CappedDiagonalTargetOf(
            float3 horizontal,
            float speed,
            float3 futureRoot,
            quaternion rotation,
            float sideSign,
            in CharacterProportions body
        )
        {
            float3 direction = horizontal / speed;
            float3 separationAxis = math.cross(direction, math.up());
            float3 bodyRight = math.mul(rotation, math.right());

            if (math.dot(separationAxis, bodyRight) > 0f)
                separationAxis = -separationAxis;

            float halfSeparation = body.MinFootSeparation * HALF;
            float horizontalReach = math.sqrt(math.max(body.LegReach * body.LegReach - body.LegDrop * body.LegDrop, 0f));
            float forwardReach = math.sqrt(math.max(horizontalReach * horizontalReach - halfSeparation * halfSeparation, 0f));

            return futureRoot
                + direction * forwardReach
                - separationAxis * (sideSign * halfSeparation);
        }

        /// <summary>Цель приставного шага: ведущая стопа — к боковому пределу, отставшая — к средней линии.</summary>
        /// <remarks>
        /// На пределе вылета обе ставятся у боковой границы и разводятся вдоль корпуса, иначе опора кончала вылет
        /// до своей полуфазы. Продольный разнос привязан к роли, а не к имени ноги: ведущая чуть позади,
        /// догоняющая чуть впереди — иначе влево и вправо выглядели разными походками.
        /// </remarks>
        private static float3 SidewaysTargetOf(
            float3 target,
            float3 horizontal,
            float3 futureRoot,
            quaternion rotation,
            float sideSign,
            bool isAtReachLimit,
            in CharacterProportions body
        )
        {
            quaternion inverse = math.inverse(rotation);
            float3 localVelocity = math.mul(inverse, horizontal);
            float3 localTarget = math.mul(inverse, target - futureRoot);
            float movementSide = localVelocity.x >= 0f ? POSITIVE_SIDE : NEGATIVE_SIDE;
            bool isLeadingFoot = sideSign == movementSide;
            float trailingSide = isAtReachLimit ? body.MaxFootSideways : 0f;
            float lengthwiseSign = isLeadingFoot ? LEADING_FOOT_BACK : TRAILING_FOOT_FORWARD;

            localTarget.x = movementSide * (isLeadingFoot ? body.MaxFootSideways : trailingSide);
            localTarget.z += lengthwiseSign * body.StanceHalfWidth;

            return futureRoot + math.mul(rotation, localTarget);
        }

        private static float GroundOrDefault(IWorld world, float3 point, float fallback, CharacterAnimationSettings settings)
        {
            bool hasGround = TryFindGround(world, point, settings.Legs.GroundProbeUp, settings.Legs.GroundProbeDown, out float ground);

            return hasGround ? ground : fallback;
        }

        private static bool IsInsideSolid(IWorld world, float3 point)
        {
            int3 block = new int3((int)math.floor(point.x), (int)math.floor(point.y), (int)math.floor(point.z));

            return world.IsSolid(block);
        }
    }
}
