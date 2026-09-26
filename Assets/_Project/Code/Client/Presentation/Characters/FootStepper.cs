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
    ///
    /// <b>Все пределы выводятся из пропорций, а не задаются числом.</b> Вылет стопы — это
    /// длина ноги, а не настройка: у персонажа таз стоит на 0.31 м, и разрешать стопе уезжать
    /// на 0.8 м значит рисовать ногу втрое длиннее собственной. Настройки задают только доли.
    /// </remarks>
    public static class FootStepper
    {
        /// <summary>Сколько шагов делает выдавливание стопы из твёрдого блока.</summary>
        private const int PUSH_OUT_STEPS = 4;

        /// <summary>Допуск, с которым длина шага считается упёршейся в предел вылета.</summary>
        /// <remarks>
        /// Доля, а не метры: предел выводится из пропорций и у разных персонажей разный.
        /// Сравнивать здесь через <c>math.EPSILON</c> нельзя — длина шага приходит из деления
        /// и умножения на скорость, и последний бит мантиссы гуляет.
        /// </remarks>
        private const float REACH_LIMIT_TOLERANCE = 0.999f;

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
        /// Наибольший вылет стопы <b>вперёд</b> от её дома.
        /// </summary>
        /// <remarks>
        /// Диагональ разложена на три катета: гипотенуза — предельное расстояние от таза
        /// до щиколотки, а из неё вычитаются перепад высоты и полуширина стойки, потому что
        /// оба уже заняты. Раньше полуширина стойки не вычиталась — и длина шага выходила
        /// больше, чем ограничение вылета потом разрешало. Стопа целилась туда, куда ей всё
        /// равно не давали встать, ограничение сжимало вынос, и походка вырождалась
        /// в топтание вбок.
        ///
        /// Число получается небольшим — при тазе на 0.31 м вылет около 0.18 м, — и это
        /// не ошибка, а честная анатомия персонажа с короткими ногами.
        /// </remarks>
        public static float MaxStepReachOf(in CharacterProportions body)
        {
            return MaxStepReachOf(body, new float3(body.StanceHalfWidth, 0f, 0f), new float3(0f, 0f, 1f));
        }

        /// <summary>
        /// Наибольший вылет стопы от её дома в заданном направлении, в осях тела.
        /// </summary>
        /// <remarks>
        /// <b>Вбок нога достаёт не так далеко, как вперёд, и считать это надо честно.</b>
        /// Дом стопы уже отведён вбок на полуширину стойки, то есть часть поперечного вылета
        /// израсходована. Шагая вперёд, стопа тратит оставшийся вылет целиком на длину шага;
        /// шагая наружу — упирается почти сразу, а шагая внутрь, к средней линии, наоборот,
        /// получает вылет с запасом. Ровно так и устроен приставной шаг у живого человека:
        /// ведущая нога отходит вбок немного, отставшая подтягивается к ней широко.
        ///
        /// Общий предел на все направления считал прежний вариант — и на ходьбе боком
        /// целился туда, куда нога не достаёт. Ограничение потом подтягивало стопу к тазу,
        /// снаружи это выглядело так: одна нога замерла в крайнем положении и скользит,
        /// вторая встаёт под тело и сливается с первой.
        ///
        /// Считается пересечение луча из дома с шаром достижимости вокруг таза, спроецированным
        /// на горизонталь: <c>|дом + t·направление| = горизонтальныйВылет</c>.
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

        /// <summary>
        /// Период одной ноги: сколько проходит между двумя её постановками.
        /// </summary>
        /// <remarks>
        /// <b>Частота выводится из скорости, а не задаётся числом.</b> Длину шага задаёт
        /// анатомия, и она не тянется: чтобы пройти метр, коротконогий персонаж обязан
        /// сделать больше шагов, а не шагнуть шире. Раньше частота была константой,
        /// а длина шага выводилась из неё — и на бегу требовала вылета в 1.3 м, то есть
        /// вчетверо больше ноги. Снаружи это и выглядело как отставание ног от тела.
        ///
        /// Сверху частота всё же ограничена: ноги, мелькающие двадцать раз в секунду,
        /// читаются хуже, чем небольшое проскальзывание. Упёрлись в предел — остаток
        /// разницы гасит ограничение вылета в <see cref="FootPlacement"/>, то есть опорная
        /// стопа начинает скользить. Это сознательный размен, а не недосмотр.
        ///
        /// <b>Вылет тратится только на опоре, а не за весь период.</b> Пока стопа в переносе,
        /// она летит по воздуху и вылет не расходует. Прежняя формула отдавала на дугу весь
        /// период целиком и потому требовала шагать в полтора раза чаще, чем нужно
        /// геометрически: на спокойных 2 м/с выходило 4.3 шага в секунду там, где хватало
        /// 2.8. Ровно это и читалось как мельтешение — на всех скоростях сразу, а не только
        /// на бегу.
        ///
        /// Уравнение при этом решается точно, а не подбором. Перенос — это доля периода,
        /// обрезанная снизу и сверху целыми тиками, поэтому случаев ровно три: доля попала
        /// между границами (тогда период — это опора, делённая на оставшуюся долю) либо
        /// упёрлась в одну из них (тогда период — опора плюс сама граница). Приближение
        /// сходилось медленно и оставляло длину шага на полпроцента ниже предела вылета,
        /// а на этом сравнении стоит выбор боковой раскладки стоп — см.
        /// <see cref="IsGaitAtReachLimit"/>.
        ///
        /// <b>Доля переноса приходит параметром, а не из настроек ног</b>, потому что она
        /// принадлежит походке: у шага четвероногого стопа стоит три четверти цикла, у рыси —
        /// половину. Двуногий передаёт сюда число из настроек ног, как и раньше.
        /// </remarks>
        public static float StepPeriodOf(float speed, in CharacterProportions body, float swingShare, CharacterAnimationSettings settings)
        {
            float fastest = 2f / math.max(settings.Legs.MaxStepsPerSecond, math.EPSILON);
            float slowest = 2f / math.max(settings.Legs.MinStepsPerSecond, math.EPSILON);

            if (speed <= math.EPSILON)
                return slowest;

            float stance = 2f * UsableStepReachOf(MaxStepReachOf(body), settings) / speed;
            float longestSwing = settings.Legs.MaxSwingTicks * SimulationTime.TICK_DELTA;
            float shortestSwing = math.min(settings.Legs.MinSwingTicks * SimulationTime.TICK_DELTA, longestSwing);
            float unbounded = stance / math.max(1f - swingShare, math.EPSILON);
            float swing = math.clamp(unbounded * swingShare, shortestSwing, longestSwing);

            return math.clamp(stance + swing, fastest, slowest);
        }

        /// <summary>Период общей фазы с учётом и линейного движения, и разворота корпуса.</summary>
        /// <remarks>
        /// На месте линейный период всегда самый медленный. Использовать его для перешага
        /// нельзя: при быстром развороте соседняя стопа ждёт полупериода медленной ходьбы
        /// и успевает оказаться за спиной. Угловой период даёт каждой стопе один полный
        /// предел допустимого разворота между соседними отрывами, но по-прежнему уважает
        /// общий потолок частоты шагов.
        /// </remarks>
        public static float GaitPeriodOf(
            float speed,
            float turnRate,
            in CharacterProportions body,
            float swingShare,
            CharacterAnimationSettings settings)
        {
            float linearPeriod = StepPeriodOf(speed, body, swingShare, settings);
            float angularSpeed = math.abs(turnRate);

            if (angularSpeed <= math.EPSILON)
                return linearPeriod;

            float fastest = 2f / math.max(settings.Legs.MaxStepsPerSecond, math.EPSILON);
            float angularPeriod = 2f * math.radians(settings.Legs.MaxFootYawDrift) / angularSpeed;

            return math.max(math.min(linearPeriod, angularPeriod), fastest);
        }

        /// <summary>Длительность переноса в секундах: доля шагового периода, но не короче пары тиков.</summary>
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

        /// <summary>
        /// Половина длины шага: на столько стопа уходит вперёд от дома при постановке
        /// и на столько же отстаёт, прежде чем шагнуть снова.
        /// </summary>
        /// <remarks>
        /// За время опоры тело проходит целый шаг, значит стопа обязана уйти на его половину
        /// вперёд и на половину назад. Сверху обрезается вылетом ноги — и именно этот
        /// предел, а не настройка, отвечает за то, что стопа больше не уезжает от тела.
        /// </remarks>
        public static float HalfStepLengthOf(float speed, in CharacterProportions body, float swingShare, CharacterAnimationSettings settings)
        {
            return HalfStepLengthOf(speed, MaxStepReachOf(body), body, swingShare, settings);
        }

        /// <summary>Та же половина шага, но с уже посчитанным пределом вылета в нужную сторону.</summary>
        public static float HalfStepLengthOf(
            float speed,
            float maxReach,
            in CharacterProportions body,
            float swingShare,
            CharacterAnimationSettings settings)
        {
            float period = StepPeriodOf(speed, body, swingShare, settings);
            float stanceSeconds = math.max(period - SwingSecondsOf(speed, body, swingShare, settings), 0f);
            float usable = UsableStepReachOf(maxReach, settings);

            return math.clamp(stanceSeconds * speed * 0.5f, math.min(settings.Legs.MinStepLength, usable), usable);
        }

        /// <summary>
        /// Какую часть вылета ноги походке разрешено занимать.
        /// </summary>
        /// <remarks>
        /// Запас обязателен. Шаг рассчитан так, что в момент отрыва стопа отстоит от дома
        /// ровно на половину шага — то есть при нулевом запасе она в этот момент уже висит
        /// на самом пределе длины ноги. Дальше ей может понадобиться подождать: соседняя
        /// нога ещё в переносе, либо не вышел запрет на слишком частый шаг. За время
        /// ожидания тело уезжает, стопа выходит за предел, и ограничение вылета начинает
        /// тащить её за тазом — снаружи это ровно то самое скольжение опорной ноги
        /// со скоростью тела.
        /// </remarks>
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
            in CharacterProportions body)
        {
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);

            if (math.length(horizontal) <= math.EPSILON)
                return MaxStepReachOf(body);

            quaternion inverse = math.inverse(rotation);

            return MaxStepReachOf(body, math.mul(inverse, home - root), math.mul(inverse, horizontal));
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
        /// которое опирается на блок выше.
        ///
        /// Для преимущественно бокового движения общий «полушаг по скорости» не подходит:
        /// он ставит обе ноги почти в обычную стойку. Ведущая стопа целится в доступный
        /// боковой предел, а отставшая на малой скорости — к средней линии. На предельной
        /// частоте обе ставятся у передней боковой границы и разводятся вдоль корпуса:
        /// иначе опора заканчивает вылет до следующей своей полуфазы и скользит за телом.
        ///
        /// У быстрого диагонального шага похожая геометрия, но пара строится симметрично
        /// относительно направления движения. Половина минимального разведения резервируется
        /// поперёк траектории сразу, поэтому финальной страховке не приходится двигать уже
        /// поставленную стопу по земле.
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
            float swingShare,
            CharacterAnimationSettings settings)
        {
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float speed = math.length(horizontal);
            float reach = StepReachOf(home, velocity, root, rotation, body);
            float3 lead = horizontal * (swingSeconds * settings.Legs.StepLeadShare);

            if (speed > math.EPSILON)
                lead += horizontal / speed * HalfStepLengthOf(speed, reach, body, swingShare, settings);

            float3 target = home + lead;

            // Обрезается вылет от того дома, который будет в КОНЦЕ переноса, а не от нынешнего.
            // От нынешнего он обрезал каждый шаг на бегу: вынос по построению равен половине
            // шага плюс путь тела за перенос, то есть заведомо больше вылета ноги, и клемп
            // срабатывал всегда. Шаг выходил короче задуманного, стопа приземлялась почти
            // под телом — это и была часть жалобы «ноги почти не двигаются вперёд».
            float3 futureHome = home + horizontal * swingSeconds;

            // Границы половин тоже считаются в БУДУЩЕЙ системе тела: стопа встанет через
            // перенос, а к тому времени тело уедет. В нынешней они срезали каждый шаг вбок.
            float3 futureRoot = root + horizontal * swingSeconds;

            bool isAtReachLimit = IsGaitAtReachLimit(speed, body, swingShare, settings);

            bool isCappedDiagonal = isAtReachLimit && IsDiagonalMovement(velocity, rotation);

            if (isCappedDiagonal)
            {
                float3 direction = horizontal / speed;
                float3 separationAxis = math.cross(direction, math.up());
                float3 bodyRight = math.mul(rotation, math.right());

                // Эта ось ведёт от центра пары к ЛЕВОЙ стопе. У cross(direction, up)
                // знак меняется вместе с продольной составляющей движения, поэтому на
                // задних диагоналях левая и правая цели раньше менялись местами.
                if (math.dot(separationAxis, bodyRight) > 0f)
                    separationAxis = -separationAxis;

                float halfSeparation = body.MinFootSeparation * 0.5f;
                float horizontalReach = math.sqrt(math.max(
                    body.LegReach * body.LegReach - body.LegDrop * body.LegDrop,
                    0f));
                float forwardReach = math.sqrt(math.max(
                    horizontalReach * horizontalReach - halfSeparation * halfSeparation,
                    0f));

                target = futureRoot
                    + direction * forwardReach
                    - separationAxis * (sideSign * halfSeparation);
            }

            target = ClampedToReach(target, futureHome, reach);

            if (IsSidewaysMovement(velocity, rotation))
            {
                quaternion inverse = math.inverse(rotation);
                float3 localVelocity = math.mul(inverse, horizontal);
                float3 localTarget = math.mul(inverse, target - futureRoot);
                float movementSide = localVelocity.x >= 0f ? 1f : -1f;
                bool isLeadingFoot = sideSign == movementSide;
                float trailingSide = isAtReachLimit ? body.MaxFootSideways : 0f;

                localTarget.x = movementSide * (isLeadingFoot ? body.MaxFootSideways : trailingSide);
                // Продольный рисунок привязан к роли в шаге, а не к имени ноги. Иначе
                // ведущая справа оказывалась впереди, а ведущая слева — позади, и два
                // направления выглядели как разные походки. Сохраняем удачный левый рисунок:
                // ведущая стопа чуть позади, догоняющая — чуть впереди.
                localTarget.z += (isLeadingFoot ? -1f : 1f) * body.StanceHalfWidth;
                target = futureRoot + math.mul(rotation, localTarget);
            }
            else if (isCappedDiagonal == false)
            {
                target = ClampedBesideOther(target, otherFoot, futureRoot, rotation, sideSign, body);
            }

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

        /// <summary>
        /// Работает ли походка на пределе вылета ноги: шаг уже такой длинный, какой нога
        /// вообще позволяет.
        /// </summary>
        /// <remarks>
        /// Раньше здесь стоял другой вопрос — «упёрлась ли частота в потолок». Отвечал он
        /// на то же самое ровно до тех пор, пока частота была завышена и потолок срабатывал
        /// на любом беге. После починки периода потолок на беге больше не срабатывает,
        /// и вопрос про частоту начал отвечать «нет» там, где нога по-прежнему вытянута
        /// до предела. Ставить в этот момент отставшую стопу к средней линии нельзя:
        /// вылета ей до следующего своего шага не хватает, и она едет по земле за телом.
        ///
        /// Спрашивать надо именно про вылет. Он же и был настоящей причиной обеих широких
        /// раскладок — боковой и диагональной: обе разводят стопы туда, где им хватит ноги
        /// дожить до своей полуфазы.
        /// </remarks>
        public static bool IsGaitAtReachLimit(
            float speed,
            in CharacterProportions body,
            float swingShare,
            CharacterAnimationSettings settings)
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

        /// <summary>
        /// Не даёт стопе заступить за соседку и уйти слишком широко в сторону.
        /// </summary>
        /// <remarks>
        /// <b>Граница проходит по второй стопе, а не по средней линии тела</b>, и это
        /// принципиально. По средней линии она стояла раньше — и ломала ходьбу боком: при
        /// движении вправо правая стопа отходила вправо, а левой было запрещено пересечь
        /// центр, то есть догнать тело она не могла в принципе и волочилась позади,
        /// сколько ни шагай. Живой человек в приставном шаге ведёт себя ровно наоборот:
        /// одна нога отходит, вторая подтягивается к ней почти вплотную, не заступая.
        ///
        /// Считается в осях тела, а не мира: «своя сторона» определена относительно курса
        /// корпуса.
        /// </remarks>
        public static float3 ClampedBesideOther(
            float3 target,
            float3 otherFoot,
            float3 root,
            quaternion rotation,
            float sideSign,
            in CharacterProportions body)
        {
            quaternion inverse = math.inverse(rotation);
            float3 local = math.mul(inverse, target - root);
            float otherSide = math.mul(inverse, otherFoot - root).x * sideSign;

            // Ближе этого к соседке нельзя — и всё. Пола на своей половине здесь нет
            // намеренно: он и делал ходьбу боком невозможной. Отставшая нога обязана иметь
            // право перейти среднюю линию и подтянуться к уехавшей вбок соседке вплотную,
            // как в приставном шаге у живого человека. Прежняя версия брала максимум
            // с полушириной стойки — и тем возвращала запрет ровно в том же месте,
            // где он якобы снимался.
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
        /// <b>Опора под телом не щупается, когда персонаж стоит на земле.</b> Позиция
        /// сущности — это ступни, значит опора ровно на уровне <c>root.y</c>, и знает это
        /// симуляция, а не щуп. Щуп здесь врал в самом важном случае: коробка персонажа
        /// шириной 0.8 опирается на блок, а центр тела уже висит над соседней колонкой,
        /// которая на блок ниже. Щуп идёт по колонке центра, находит нижний блок и объявляет
        /// его опорой тела — после чего обе стопы получают разрешение уехать на блок вниз
        /// от того места, на котором персонаж на самом деле стоит.
        ///
        /// <b>Не нашлось опоры и под телом — берётся уровень самого тела</b>, а не высота
        /// точки: стопа, отставшая в падении, иначе объявляет своей опорой саму себя.
        /// </remarks>
        public static float SupportedGroundOf(
            IWorld world,
            float3 root,
            float3 point,
            bool isGrounded,
            CharacterAnimationSettings settings)
        {
            bool hasRootGround = isGrounded
                || TryFindGround(world, root, settings.Legs.GroundProbeUp, settings.Legs.GroundProbeDown, out _);

            float rootGround = isGrounded
                ? root.y
                : GroundOrDefault(world, root, root.y, settings);

            bool hasGround = TryFindGround(world, point, settings.Legs.GroundProbeUp, settings.Legs.GroundProbeDown, out float ground);

            if (hasRootGround == false)
                return hasGround ? ground : root.y;

            if (hasGround == false)
                return rootGround;

            return math.clamp(ground, rootGround - settings.Legs.MaxFootGroundDrop, rootGround + settings.Legs.MaxFootRise);
        }

        private static float GroundOrDefault(IWorld world, float3 point, float fallback, CharacterAnimationSettings settings)
        {
            return TryFindGround(world, point, settings.Legs.GroundProbeUp, settings.Legs.GroundProbeDown, out float ground)
                ? ground
                : fallback;
        }

        /// <summary>Есть ли под телом опора: запасной признак земли, когда флаг симуляции недоступен.</summary>
        public static bool HasGroundUnder(IWorld world, float3 root, CharacterAnimationSettings settings)
        {
            return TryFindGround(world, root, settings.Legs.GroundProbeUp, settings.Legs.GroundProbeDown, out float _);
        }

        /// <summary>
        /// Не даёт точке уйти от сустава дальше вылета, сохраняя направление.
        /// </summary>
        /// <remarks>
        /// Это и есть та «естественность от ограничений», ради которой обычно берут решатель
        /// IK: достижимое множество конечной кости — шар вокруг сустава. Считать его шаром
        /// дешевле и честнее, чем гнуть невидимые бедро и голень ради того же результата.
        /// </remarks>
        public static float3 ClampedToJoint(float3 point, float3 joint, float maxDistance)
        {
            float3 offset = point - joint;
            float distance = math.length(offset);

            if (distance <= maxDistance || distance <= math.EPSILON)
                return point;

            return joint + offset / distance * maxDistance;
        }

        /// <summary>
        /// Опускает точку под сустав: конечность не имеет права оказаться выше него.
        /// </summary>
        /// <remarks>
        /// Правило пользователя дословно: ноги всегда ниже тела. Держится безусловно,
        /// в любом режиме, последним действием — а не как побочный эффект сглаживания.
        /// Именно сглаживание его и нарушало: в падении на терминальной скорости стопа
        /// отставала от корня на метры и всплывала над тазом.
        /// </remarks>
        public static float3 BelowJoint(float3 point, float jointHeight, float clearance)
        {
            point.y = math.min(point.y, jointHeight - clearance);

            return point;
        }

        /// <summary>
        /// Загоняет стопу в достижимое от таза множество: ниже сустава на зазор, не дальше
        /// вылета и <b>не ближе к средней линии, чем ширина стойки</b>.
        /// </summary>
        /// <remarks>
        /// Три ограничения обязаны выполняться одновременно, поэтому считаются разом,
        /// а не тремя вызовами подряд: каждый следующий ломал бы предыдущий.
        ///
        /// <b>Поперечная составляющая защищена, продольная — нет, и это главное здесь.</b>
        /// Прежняя версия сжимала весь горизонтальный вынос равномерно: чем ниже стопа
        /// относительно таза, тем меньше бюджет, а на взлёте прыжка перепад догонял всю
        /// длину ноги, бюджет обращался в ноль — и обе стопы сходились в одну точку прямо
        /// под тазом. Оттуда же росла жалоба «на ходу стопы почти не двигаются вперёд,
        /// а ездят вбок»: равномерное сжатие било по продольной составляющей ровно так же,
        /// как по поперечной, и походка вырождалась в топтание.
        ///
        /// Поэтому перепад высоты сверху ограничен так, чтобы поперечного бюджета всегда
        /// хватало на полуширину стойки, а остаток вылета целиком отдаётся шагу вперёд.
        /// Стопы теперь не могут сойтись ни при каком перепаде — ни на взлёте, ни при
        /// касании, ни на краю блока.
        ///
        /// Это ровно то, что даёт решатель IK своим достижимым множеством, — только явно,
        /// с разными правилами по осям и без гнутья невидимых костей.
        /// </remarks>
        /// <summary>Держит точку в пределах длины ноги и больше ничего не требует.</summary>
        /// <remarks>
        /// Для авторской стопы действия. Правило «стопа всегда ниже таза» — про ходьбу:
        /// оно держит шагатель от поз, в которых нога подламывается под себя. У пинка это
        /// правило обрезало ровно то, ради чего пинок и рисуют, поэтому пользователь его
        /// здесь снял: колено выше таза — нормальная фаза удара ногой.
        ///
        /// Длина ноги остаётся: стопа, уехавшая дальше неё, отрывается от тела.
        /// </remarks>
        public static float3 WithinJointReach(float3 point, float3 joint, float reach)
        {
            float3 offset = point - joint;
            float distance = math.length(offset);

            if (distance <= reach || distance <= math.EPSILON)
                return point;

            return joint + offset * (reach / distance);
        }

        public static float3 ConstrainedToJoint(
            float3 point,
            float3 joint,
            quaternion rotation,
            float reach,
            float clearance,
            float lateralFloor)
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

            // Горизонталь ужимается целиком и пропорционально, а не по осям поочерёдно.
            // Прежний порядок — сначала обрезать поперечный вылет, потом отдать продольному
            // остаток `sqrt(horizontal² - lateral²)` — даёт обрыв: у корня возле нуля
            // производная бесконечна, и последний сантиметр поперечного ухода сдвигал стопу
            // вперёд сразу на семь. На стрейфе это и была та самая скользящая опорная нога.
            if (length > horizontal && length > math.EPSILON)
                flat *= horizontal / length;

            return joint + math.mul(rotation, new float3(flat.x, local.y, flat.y));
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

        /// <summary>Тот же экспоненциальный догон для одного числа.</summary>
        public static float SmoothedScalar(float current, float desired, float deltaTime, float timeConstant)
        {
            if (timeConstant <= math.EPSILON)
                return desired;

            return math.lerp(current, desired, 1f - math.exp(-deltaTime / timeConstant));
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
