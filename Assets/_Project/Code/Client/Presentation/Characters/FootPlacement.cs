using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Постановка двух стоп одного персонажа: где они стоят, какая идёт в переносе
    /// и что делать, когда опоры под ними нет.
    /// </summary>
    /// <remarks>
    /// Состояние шагателя живёт здесь, а не в компонентах Entitas, и это сознательно
    /// (обоснование — в <c>decisions.md</c>): по сети оно не едет, при откате предсказания
    /// не переигрывается и вообще ничего не решает в игре. Класс при этом не знает ни про
    /// Unity-объекты, ни про кости — только точки в мире, — поэтому проверяется тестами
    /// без сцены.
    ///
    /// <b>Главное правило: опорная стопа не двигается и не сглаживается.</b> Пока нога
    /// опорная, её точка не пересчитывается и не подтягивается — она просто лежит в поле.
    /// Проскальзывание становится невозможным по построению.
    ///
    /// <b>Второе правило, и оно сильнее первого: стопа всегда ниже таза и всегда в пределах
    /// длины ноги.</b> Держится безусловно, последним действием, в любом режиме — см.
    /// <see cref="Constrain"/>. Это то самое ограничение достижимого множества, ради которого
    /// обычно заводят решатель IK; считается оно шаром вокруг сустава и стоит десяток строк.
    /// Когда тело едет быстрее, чем ноги успевают переставляться, именно оно и подтягивает
    /// отставшую стопу — то есть опорная стопа начинает скользить. Это сознательный размен:
    /// проскальзывание читается лучше, чем нога, растянутая на метр за спину.
    ///
    /// <b>Три режима на стопу.</b> Опорная стоит намертво. В переносе идёт по дуге за
    /// отведённое время и в конце встаёт точно в цель. В режиме догона (воздух, приземление)
    /// сглаженно тянется к желаемой точке.
    ///
    /// <b>Одна общая фаза назначает отрывы обеих ног.</b> Расстояние от дома и угол корпуса
    /// больше не запускают каждую стопу независимо: они только говорят, что назначенной
    /// общей фазой ноге пора шагнуть. После отрыва очередь переходит соседке и открывается
    /// не раньше чем через полупериода. Поэтому одно событие — приземление или поворот —
    /// не может сорвать обе стопы с земли одним кадром.
    /// </remarks>
    public sealed class FootPlacement
    {
        /// <summary>Сколько «отдыха» приписывается стопам при первой постановке.</summary>
        /// <remarks>
        /// Любое число больше шагового периода: смысл в том, чтобы ограничение частоты
        /// не задержало первый шаг после появления, телепорта или коррекции предсказания.
        /// </remarks>
        private const float INITIAL_REST_SECONDS = 10f;

        private Foot _left;
        private Foot _right;
        private float3 _previousRoot;
        private float _previousBodyYaw;
        private float _gaitPhase;
        private float _stepPhaseProgress;
        private float3 _bodyVelocity;
        private float3 _leftHome;
        private float3 _rightHome;
        private float3 _hip;
        private quaternion _rotation = quaternion.identity;
        private FootSide _nextStepSide;
        private bool _isInitialized;
        private bool _hasStepSequence;
        private bool _isStoppingRecovery;
        private bool _wasAirborne;
        private float _stoppingSwingSeconds;

        /// <summary>Точка щиколотки левой стопы, которую надо нарисовать в этом кадре.</summary>
        public float3 LeftFoot => _left.Rendered;

        /// <summary>Точка щиколотки правой стопы, которую надо нарисовать в этом кадре.</summary>
        public float3 RightFoot => _right.Rendered;

        /// <summary>Курс левой стопы в радианах.</summary>
        public float LeftYaw => _left.RenderedYaw;

        /// <summary>Курс правой стопы в радианах.</summary>
        public float RightYaw => _right.RenderedYaw;

        /// <summary>Угол носка левой стопы вниз, в радианах.</summary>
        public float LeftPitch => _left.Pitch;

        /// <summary>Угол носка правой стопы вниз, в радианах.</summary>
        public float RightPitch => _right.Pitch;

        /// <summary>
        /// Фаза походки: ноль в момент отрыва левой стопы, половина — правой.
        /// </summary>
        /// <remarks>
        /// Нужна вторичному движению: мах кистями идёт в противофазе ногам, покачивание
        /// и крен корпуса — от той же фазы. Между шагами она едет сама по текущему шаговому
        /// периоду, а на каждом отрыве защёлкивается — так она остаётся привязанной
        /// к настоящим шагам, а не живёт своей жизнью.
        /// </remarks>
        public float GaitPhase => _gaitPhase;

        /// <summary>Скорость видимого тела, посчитанная по смещению корня за кадр.</summary>
        /// <remarks>
        /// Берётся отсюда, а не из компонентов сущности, ровно по той же причине, по которой
        /// шагатель считает от сглаженного объекта: вторичное движение обязано отвечать тому,
        /// что видно на экране, а не тому, что посчитала симуляция.
        /// </remarks>
        public float3 BodyVelocity => _bodyVelocity;

        /// <summary>Летит ли персонаж. Приходит флагом из симуляции, а не выводится щупом.</summary>
        public bool IsAirborne => _wasAirborne;

        /// <summary>Идёт ли перенос хотя бы одной стопы.</summary>
        public bool IsStepping => _left.Mode == FootMode.Stepping || _right.Mode == FootMode.Stepping;

        /// <summary>Стоит ли левая стопа на земле, то есть не двигается вовсе.</summary>
        public bool IsLeftPlanted => _left.Mode == FootMode.Planted;

        /// <summary>Стоит ли правая стопа на земле, то есть не двигается вовсе.</summary>
        public bool IsRightPlanted => _right.Mode == FootMode.Planted;

        /// <summary>Дом левой стопы: точка, к которой её тянет тело.</summary>
        /// <remarks>
        /// Наружу отдаётся ради гизмо: отход стопы от дома — главное число шагателя,
        /// и увидеть его глазами дешевле, чем вычитать из лога.
        /// </remarks>
        public float3 LeftHome => _leftHome;

        /// <summary>Дом правой стопы.</summary>
        public float3 RightHome => _rightHome;

        /// <summary>Точка тазового сустава в мире: от неё считаются оба ограничения ног.</summary>
        public float3 Hip => _hip;

        /// <summary>
        /// Считает один кадр постановки. Корень — ступни персонажа, поворот — курс корпуса.
        /// </summary>
        /// <param name="isGrounded">
        /// Флаг опоры <b>из симуляции</b>. Раньше шагатель выводил его сам щупом на 1.2 м вниз —
        /// и объявлял приземление за метр с лишним до касания: присед успевал распрямиться
        /// до того, как персонаж коснётся земли, и удара не было видно вовсе.
        /// </param>
        public void Update(
            float3 root,
            quaternion rotation,
            in CharacterProportions body,
            bool isGrounded,
            float deltaTime,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            float3 shift = root - _previousRoot;
            float bodyYaw = YawOf(rotation);
            bool isTeleport = math.length(shift) > settings.Legs.TeleportThreshold;

            _hip = root + new float3(0f, body.HipHeight, 0f);
            _rotation = rotation;

            float3 homeLeft = HomeOf(root, rotation, -body.StanceHalfWidth, body, isGrounded, world, settings);
            float3 homeRight = HomeOf(root, rotation, body.StanceHalfWidth, body, isGrounded, world, settings);

            _leftHome = Constrain(homeLeft, body);
            _rightHome = Constrain(homeRight, body);

            if (_isInitialized == false || isTeleport)
            {
                _isInitialized = true;
                _wasAirborne = false;

                Plant(ref _left, _leftHome, bodyYaw);
                Plant(ref _right, _rightHome, bodyYaw);

                // Первый шаг ограничением частоты не задерживается. Задержанный, он копит
                // отход от дома вдвое больше обычного — и обе ноги уходят в перенос разом,
                // потому что отставшей это разрешено. Снаружи это выглядит как подскок
                // на старте движения.
                _left.SinceStep = INITIAL_REST_SECONDS;
                _right.SinceStep = INITIAL_REST_SECONDS;

                _left.Pitch = 0f;
                _right.Pitch = 0f;
                _isStoppingRecovery = false;

                ResetStepSequence();

                Remember(root, bodyYaw);

                return;
            }

            float3 previousVelocity = _bodyVelocity;
            float3 velocity = deltaTime > 0f ? shift / deltaTime : float3.zero;

            _bodyVelocity = velocity;

            float turnRate = deltaTime > 0f ? FootStepper.WrappedAngle(bodyYaw - _previousBodyYaw) / deltaTime : 0f;

            Remember(root, bodyYaw);

            float bodySpeed = math.length(new float3(velocity.x, 0f, velocity.z));
            float previousBodySpeed = math.length(new float3(previousVelocity.x, 0f, previousVelocity.z));
            float stoppingSpeed = settings.Legs.MinStepLength * settings.Legs.MinStepsPerSecond;
            bool isMoving = bodySpeed > stoppingSpeed;
            bool wasMoving = previousBodySpeed > stoppingSpeed;
            bool justStopped = isGrounded && _wasAirborne == false
                && isMoving == false
                && wasMoving;
            float gaitPeriod = FootStepper.GaitPeriodOf(bodySpeed, turnRate, body, settings);
            float swingSeconds = FootStepper.SwingSecondsForPeriod(gaitPeriod, settings);

            _left.SinceStep += deltaTime;
            _right.SinceStep += deltaTime;

            if (isGrounded == false)
            {
                _wasAirborne = true;
                _isStoppingRecovery = false;

                Chase(ref _left, AirTargetOf(_hip, rotation, -body.StanceHalfWidth, body, settings), bodyYaw, deltaTime, settings);
                Chase(ref _right, AirTargetOf(_hip, rotation, body.StanceHalfWidth, body, settings), bodyYaw, deltaTime, settings);

                ApplyPitch(ref _left, deltaTime, settings);
                ApplyPitch(ref _right, deltaTime, settings);
                ApplyConstraints(body);

                return;
            }

            // Приземление: стопы доезжают до земли переносом, а не догоном, и режим воздуха
            // снимается сразу. Раньше он снимался по близости стопы к дому — а на бегу дом
            // убегает быстрее, чем догон его закрывает, и шагатель оставался в догоне
            // навсегда. Снаружи это выглядело так: после прыжка ноги перестают шагать.
            if (_wasAirborne)
            {
                _wasAirborne = false;
                _isStoppingRecovery = false;

                StartLanding(ref _left, _leftHome, bodyYaw, swingSeconds);
                StartLanding(ref _right, _rightHome, bodyYaw, swingSeconds);

                // После общего касания новый цикл начинает нога по направлению движения.
                // Дальше ноги чередуются общей фазой, поэтому одинаковое состояние двух
                // приземлившихся стоп больше не может сорвать их с земли одним кадром.
                BeginStepSequence(LeadingSideOf(velocity, rotation));
            }

            // Цель приземления обновляется каждый кадр. Захваченная один раз в момент
            // касания, она берётся от сглаженного графического объекта, который в этот кадр
            // ещё не осел, — и стопа встаёт на пару сантиметров выше земли и остаётся так
            // стоять, потому что опорная нога не пересчитывается.
            if (_left.IsLanding)
                _left.SwingTo = _leftHome;

            if (_right.IsLanding)
                _right.SwingTo = _rightHome;

            if (isMoving)
                _isStoppingRecovery = false;

            bool ownsStoppingRecovery = isMoving == false
                && UpdateStoppingRecovery(justStopped, previousBodySpeed, bodyYaw, body, settings);

            if (ownsStoppingRecovery == false)
            {
                UpdateStepTargetConstraints(ref _left, _right, root, rotation, velocity, -1f, deltaTime, body, settings);
                UpdateStepTargetConstraints(ref _right, _left, root, rotation, velocity, 1f, deltaTime, body, settings);
            }

            Advance(ref _left, deltaTime);
            Advance(ref _right, deltaTime);

            AdvanceGaitPhase(gaitPeriod, deltaTime);

            if (ownsStoppingRecovery == false)
                TryStartScheduledStep(root, rotation, velocity, bodyYaw, turnRate, gaitPeriod, deltaTime, body, swingSeconds, world, settings);

            Render(ref _left);
            Render(ref _right);

            ApplyPitch(ref _left, deltaTime, settings);
            ApplyPitch(ref _right, deltaTime, settings);

            SettleOnGround(ref _left, root, isGrounded, deltaTime, body, world, settings);
            SettleOnGround(ref _right, root, isGrounded, deltaTime, body, world, settings);

            ApplyConstraints(body);
        }

        /// <summary>
        /// Подтягивает опорную стопу по высоте к найденной опоре.
        /// </summary>
        /// <remarks>
        /// Правится <b>только высота отрисовки</b> — точка, в которой стопа считается стоящей,
        /// не двигается, поэтому проскальзывания это не возвращает.
        ///
        /// Нужно затем, что точка постановки берётся от сглаженного графического объекта,
        /// а он в момент касания ещё не осел на землю. Стопа вставала на пару сантиметров
        /// выше и оставалась так стоять до следующего шага: опорная нога не пересчитывается
        /// по построению.
        /// </remarks>
        private static void SettleOnGround(
            ref Foot foot,
            float3 root,
            bool isGrounded,
            float deltaTime,
            in CharacterProportions body,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            if (foot.Mode != FootMode.Planted)
                return;

            float ground = FootStepper.SupportedGroundOf(world, root, foot.Position, isGrounded, settings) + body.AnkleHeight;
            float3 settled = foot.Rendered;

            settled.y = FootStepper.SmoothedScalar(settled.y, ground, deltaTime, settings.Legs.GroundSettleTimeConstant);
            foot.Rendered = settled;
        }

        /// <summary>Курс, на который смотрит поворот: угол вокруг Y в радианах.</summary>
        private static float YawOf(quaternion rotation)
        {
            float3 forward = math.mul(rotation, math.forward());

            return math.atan2(forward.x, forward.z);
        }

        /// <summary>
        /// Дом стопы: точка под телом, отведённая в сторону на полуширину стойки
        /// и посаженная на найденную опору.
        /// </summary>
        private static float3 HomeOf(
            float3 root,
            quaternion rotation,
            float sideOffset,
            in CharacterProportions body,
            bool isGrounded,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            float3 home = root + math.mul(rotation, new float3(sideOffset, 0f, 0f));

            home.y = FootStepper.SupportedGroundOf(world, root, home, isGrounded, settings) + body.AnkleHeight;

            return home;
        }

        /// <summary>
        /// Желаемая точка стопы в воздухе: под тазом, поджатая на долю длины ноги.
        /// </summary>
        /// <remarks>
        /// Считается <b>от таза</b>, а не от дома. От дома она считалась раньше — а дом
        /// в полёте вырождается в точку на уровне самих ступней, и стопа с поджатием сверху
        /// оказывалась выше таза. Ровно это и видно было на приёмке: в падении ноги
        /// задирались выше тела.
        /// </remarks>
        private static float3 AirTargetOf(
            float3 hip,
            quaternion rotation,
            float sideOffset,
            in CharacterProportions body,
            CharacterAnimationSettings settings)
        {
            float3 target = hip + math.mul(rotation, new float3(sideOffset, 0f, 0f));

            // Поджатие считается от РАБОЧЕЙ длины ноги в покое, а не от предельного вылета.
            // От предельного оно уводило стопу ниже собственных ступней, стоило разрешить
            // ноге тянуться подальше: доля-то одна, а вылет вырос.
            target.y = hip.y - body.LegDrop * settings.Legs.AirTuckShare;

            return target;
        }

        /// <summary>
        /// Загоняет точку в достижимое от таза множество: ниже таза на зазор и не дальше
        /// длины ноги.
        /// </summary>
        private float3 Constrain(float3 point, in CharacterProportions body)
        {
            return FootStepper.ConstrainedToJoint(
                point,
                _hip,
                _rotation,
                body.LegReach,
                body.FootClearance,
                body.StanceHalfWidth);
        }

        /// <summary>
        /// Накладывает ограничения ноги на то, что будет нарисовано в этом кадре.
        /// </summary>
        /// <remarks>
        /// Правится <b>только точка отрисовки</b>, а не та, в которой стопа считается стоящей.
        /// Иначе подтягивание накапливалось бы: стопа сползала бы к телу на каждом кадре,
        /// и опорная нога поехала бы даже там, где тело стоит.
        /// </remarks>
        private void ApplyConstraints(in CharacterProportions body)
        {
            _left.Rendered = Constrain(_left.Rendered, body);
            _right.Rendered = Constrain(_right.Rendered, body);

            SeparateFeet(body);
        }

        /// <summary>
        /// Разводит стопы, если они всё-таки сошлись ближе допустимого.
        /// </summary>
        /// <remarks>
        /// Страховка последней инстанции, и нужна она там, где геометрия честно не сходится:
        /// на ходьбе боком короткие ноги не достают туда, куда уезжает тело, обе стопы
        /// упираются в свои пределы с одной стороны — и ограничение вылета ставит их
        /// в одну и ту же точку. Разойтись им после этого нечем: цель шага соседку учитывает,
        /// а подтягивание к тазу — нет.
        ///
        /// Правило «стопы не сливаются в точку» держится безусловно, поэтому здесь оно
        /// и дожимается. Двигается только отрисовка; точки постановки не трогаются, так что
        /// шаг после этого считается от честных мест. При боковом и диагональном движении
        /// порядок по локальной X не навязывается: там стопы разводятся поперёк траектории,
        /// а обязательными остаются только настоящая дистанция между ними и длина ноги.
        /// </remarks>
        private void SeparateFeet(in CharacterProportions body)
        {
            quaternion inverse = math.inverse(_rotation);
            float3 localLeft = math.mul(inverse, _left.Rendered - _hip);
            float3 localRight = math.mul(inverse, _right.Rendered - _hip);
            bool hasLateralMovement = FootStepper.IsSidewaysMovement(_bodyVelocity, _rotation)
                || FootStepper.IsDiagonalMovement(_bodyVelocity, _rotation);

            // Опорную стопу разведение не двигает: она стоит на земле, и любой её сдвиг —
            // это проскальзывание, то самое, на которое жаловался пользователь. Всю поправку
            // забирает переносимая стопа. Когда обе в одном состоянии, делим пополам, как
            // и раньше.
            float leftShare = ShareOfSeparation(_left, _right);
            float rightShare = 1f - leftShare;

            if (hasLateralMovement == false && localLeft.x >= localRight.x)
            {
                // Порядок важнее расстояния: при быстром довороте соседняя стопа сама
                // продолжает перенос и может пересечь уже исправленную цель между кадрами.
                // Разводим в ТЕКУЩИХ осях корпуса, а не вдоль мировой линии между ними —
                // иначе продольный разнос маскирует заступ.
                float center = localLeft.x * rightShare + localRight.x * leftShare;

                localLeft.x = center - body.MinFootSeparation * rightShare;
                localRight.x = center + body.MinFootSeparation * leftShare;

                _left.Rendered = _hip + math.mul(_rotation, localLeft);
                _right.Rendered = _hip + math.mul(_rotation, localRight);
            }

            float3 offset = _right.Rendered - _left.Rendered;
            float3 flat = new float3(offset.x, 0f, offset.z);
            float distance = math.length(flat);

            if (distance >= body.MinFootSeparation)
                return;

            float3 axis = distance > math.EPSILON
                ? flat / distance
                : math.mul(_rotation, hasLateralMovement ? math.forward() : math.right());

            float push = body.MinFootSeparation - distance;

            _left.Rendered -= axis * (push * leftShare);
            _right.Rendered += axis * (push * rightShare);
        }

        /// <summary>Какую долю разведения берёт на себя левая стопа.</summary>
        /// <remarks>
        /// Ноль означает «левая стоит на земле и не двигается вовсе», единица — обратное.
        /// Половина остаётся там, где обе стопы в одном состоянии: обе в переносе или обе
        /// стоят. Второй случай — редкость, и делить его пополам честнее, чем выбирать
        /// сторону по номеру.
        /// </remarks>
        private static float ShareOfSeparation(in Foot left, in Foot right)
        {
            bool isLeftPlanted = left.Mode == FootMode.Planted;
            bool isRightPlanted = right.Mode == FootMode.Planted;

            if (isLeftPlanted == isRightPlanted)
                return 0.5f;

            return isLeftPlanted ? 0f : 1f;
        }

        private static void Plant(ref Foot foot, float3 point, float yaw)
        {
            foot.Position = point;
            foot.Rendered = point;
            foot.Yaw = yaw;
            foot.RenderedYaw = yaw;
            foot.Mode = FootMode.Planted;
            foot.IsLanding = false;
            foot.SinceStep = 0f;
        }

        /// <summary>
        /// Заводит перенос стопы на землю после полёта.
        /// </summary>
        /// <remarks>
        /// Переносом, а не догоном: перенос кончается точной постановкой, и после него машина
        /// возвращается к обычному шагу. Дуги у этого переноса нет — стопа идёт вниз, и подъём
        /// по дороге читался бы как лишний подскок.
        /// </remarks>
        private static void StartLanding(ref Foot foot, float3 home, float bodyYaw, float swingSeconds)
        {
            foot.SwingFrom = foot.Rendered;
            foot.SwingFromYaw = foot.RenderedYaw;
            foot.SwingFromPitch = foot.Pitch;
            foot.SwingTo = home;
            foot.SwingToYaw = bodyYaw;
            foot.SwingSeconds = swingSeconds;
            foot.ArcHeight = 0f;
            foot.Phase = 0f;
            foot.Mode = FootMode.Stepping;
            foot.IsLanding = true;
        }

        /// <summary>
        /// Последовательно возвращает стопы под остановившееся тело, всегда сохраняя одну
        /// готовую опору.
        /// </summary>
        /// <remarks>
        /// Обычная фаза на нулевой скорости намеренно медленная и могла почти полсекунды
        /// держать обе стопы в беговой позе. Остановка — отдельное событие: дальняя стопа
        /// начинает возвращение в первый же неподвижный кадр, соседняя остаётся на земле;
        /// после постановки первая становится опорой и сразу пропускает вторую.
        /// </remarks>
        private bool UpdateStoppingRecovery(
            bool justStopped,
            float previousBodySpeed,
            float bodyYaw,
            in CharacterProportions body,
            CharacterAnimationSettings settings)
        {
            if (justStopped)
            {
                _isStoppingRecovery = true;
                _stoppingSwingSeconds = FootStepper.SwingSecondsOf(previousBodySpeed, body, settings);
                ResetStepSequence();

                if (_left.Mode == FootMode.Stepping && _right.Mode == FootMode.Planted)
                    StartReturnStep(ref _left, _leftHome, bodyYaw, _stoppingSwingSeconds, settings);
                else if (_right.Mode == FootMode.Stepping && _left.Mode == FootMode.Planted)
                    StartReturnStep(ref _right, _rightHome, bodyYaw, _stoppingSwingSeconds, settings);
            }

            if (_isStoppingRecovery == false)
                return false;

            if (_left.Mode == FootMode.Stepping || _right.Mode == FootMode.Stepping)
                return true;

            float leftDrift = math.distance(_left.Position, _leftHome);
            float rightDrift = math.distance(_right.Position, _rightHome);

            if (math.max(leftDrift, rightDrift) <= 0.01f)
            {
                _isStoppingRecovery = false;
                ResetStepSequence();

                return false;
            }

            if (leftDrift >= rightDrift)
                StartReturnStep(ref _left, _leftHome, bodyYaw, _stoppingSwingSeconds, settings);
            else
                StartReturnStep(ref _right, _rightHome, bodyYaw, _stoppingSwingSeconds, settings);

            return true;
        }

        /// <summary>Начинает короткий обычный перенос прямо в дом стопы.</summary>
        private static void StartReturnStep(
            ref Foot foot,
            float3 home,
            float bodyYaw,
            float swingSeconds,
            CharacterAnimationSettings settings)
        {
            foot.SwingFrom = foot.Rendered;
            foot.SwingFromYaw = foot.RenderedYaw;
            foot.SwingFromPitch = foot.Pitch;
            foot.SwingTo = home;
            foot.SwingToYaw = bodyYaw;
            foot.SwingSeconds = swingSeconds;
            foot.ArcHeight = settings.Legs.SwingArcHeight;
            foot.Phase = 0f;
            foot.Mode = FootMode.Stepping;
            foot.IsLanding = false;
        }

        /// <summary>
        /// Пытается запустить ровно одну стопу, назначенную общей фазой походки.
        /// </summary>
        /// <remarks>
        /// Раньше обе стопы опрашивались независимо. Одинаковое событие — приземление или
        /// резкий доворот корпуса — удовлетворяло обоим триггерам в одном кадре, и обе ноги
        /// отрывались вместе. Теперь расстояние и угол только говорят, что назначенной ноге
        /// пора шагнуть; очередь и минимальный интервал принадлежат одной общей фазе.
        /// </remarks>
        private void TryStartScheduledStep(
            float3 root,
            quaternion rotation,
            float3 velocity,
            float bodyYaw,
            float turnRate,
            float gaitPeriod,
            float deltaTime,
            in CharacterProportions body,
            float swingSeconds,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            if (_hasStepSequence == false)
                BeginStepSequence(LeadingSideOf(velocity, rotation));

            bool leftMustRecoverReach = _left.Mode != FootMode.Stepping && IsOutOfReach(_left, _hip, _rotation, body);
            bool rightMustRecoverReach = _right.Mode != FootMode.Stepping && IsOutOfReach(_right, _hip, _rotation, body);

            if (FootStepper.IsDiagonalMovement(velocity, rotation))
            {
                if (_nextStepSide == FootSide.Left && leftMustRecoverReach == false && rightMustRecoverReach)
                    _nextStepSide = FootSide.Right;
                else if (_nextStepSide == FootSide.Right && rightMustRecoverReach == false && leftMustRecoverReach)
                    _nextStepSide = FootSide.Left;
            }

            float phaseGate = math.max(0.5f - deltaTime / math.max(gaitPeriod, math.EPSILON), 0f);

            if (_stepPhaseProgress + 0.0001f < phaseGate)
                return;

            bool didStart;

            if (_nextStepSide == FootSide.Left)
            {
                didStart = TryStartStep(
                    ref _left,
                    _right,
                    _leftHome,
                    -1f,
                    root,
                    rotation,
                    velocity,
                    bodyYaw,
                    turnRate,
                    _hip,
                    body,
                    swingSeconds,
                    world,
                    settings);
            }
            else
            {
                didStart = TryStartStep(
                    ref _right,
                    _left,
                    _rightHome,
                    1f,
                    root,
                    rotation,
                    velocity,
                    bodyYaw,
                    turnRate,
                    _hip,
                    body,
                    swingSeconds,
                    world,
                    settings);
            }

            if (didStart == false)
                return;

            _gaitPhase = _nextStepSide == FootSide.Left ? 0f : 0.5f;
            _stepPhaseProgress = 0f;
            _nextStepSide = _nextStepSide == FootSide.Left ? FootSide.Right : FootSide.Left;
        }

        /// <remarks>
        /// В воздухе стопы поджимаются под таз: без поджатия персонаж в прыжке выглядит
        /// висящим на выпрямленных ногах. Догон сглаженный, поэтому отрыв от земли
        /// не выглядит рывком стоп к телу.
        /// </remarks>
        private static void Chase(ref Foot foot, float3 desired, float bodyYaw, float deltaTime, CharacterAnimationSettings settings)
        {
            foot.Mode = FootMode.Chasing;
            foot.Rendered = FootStepper.SmoothedTowards(foot.Rendered, desired, deltaTime, settings.Legs.ChaseTimeConstant);
            foot.RenderedYaw = FootStepper.SmoothedAngleTowards(foot.RenderedYaw, bodyYaw, deltaTime, settings.Legs.ChaseTimeConstant);
            foot.Position = foot.Rendered;
            foot.Yaw = foot.RenderedYaw;
        }

        /// <summary>
        /// Пересчитывает ограничения цели переноса в системе координат ожидаемого приземления.
        /// </summary>
        /// <remarks>
        /// Цель выбирается при отрыве, но за время переноса корпус успевает уехать и довернуть.
        /// Обрезать её длиной ноги относительно текущего таза нельзя: так упреждение движения
        /// исчезает уже на следующем кадре. Поэтому и анатомический предел, и поперечная граница
        /// считаются от прогнозируемого положения тела в конце оставшегося переноса. У бокового
        /// приставного и быстрого диагонального шага своя явная расстановка стоп, поэтому
        /// граница по соседке им не нужна.
        /// </remarks>
        private void UpdateStepTargetConstraints(
            ref Foot foot,
            Foot other,
            float3 root,
            quaternion rotation,
            float3 velocity,
            float sideSign,
            float deltaTime,
            in CharacterProportions body,
            CharacterAnimationSettings settings)
        {
            if (foot.Mode != FootMode.Stepping || foot.IsLanding)
                return;

            float remainingSwing = math.max(foot.SwingSeconds * (1f - foot.Phase) - deltaTime, 0f);
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float3 futureRoot = root + horizontal * remainingSwing;
            float3 futureHip = futureRoot + new float3(0f, body.HipHeight, 0f);
            float speed = math.length(horizontal);
            bool isCappedDiagonal = FootStepper.IsGaitAtReachLimit(speed, body, settings)
                && FootStepper.IsDiagonalMovement(velocity, rotation);

            if (FootStepper.IsSidewaysMovement(velocity, rotation) == false && isCappedDiagonal == false)
            {
                foot.SwingTo = FootStepper.ClampedBesideOther(
                    foot.SwingTo,
                    other.Position,
                    futureRoot,
                    rotation,
                    sideSign,
                    body);
            }

            foot.SwingTo = FootStepper.ConstrainedToJoint(
                foot.SwingTo,
                futureHip,
                rotation,
                body.LegReach,
                body.FootClearance,
                body.StanceHalfWidth);
        }

        private static void Advance(ref Foot foot, float deltaTime)
        {
            if (foot.Mode != FootMode.Stepping)
                return;

            foot.Phase += deltaTime / math.max(foot.SwingSeconds, math.EPSILON);

            if (foot.Phase < 1f)
                return;

            Plant(ref foot, foot.SwingTo, foot.SwingToYaw);
        }

        /// <remarks>
        /// Триггеров шага два: стопа отошла от дома дальше порога <b>или</b> корпус
        /// развернулся дальше предела относительно курса стопы. Второй нужен для разворота
        /// на месте: там тело крутится, а расстояние до дома почти не меняется.
        ///
        /// Поверх обоих стоит запрет шагать чаще предельной частоты. Без него на бегу
        /// порог по расстоянию закрывался бы за два кадра и нога уходила бы в перенос
        /// без остановки: ноги мелькали бы двадцать раз в секунду. Остаток разницы между
        /// скоростью тела и тем, что успевают ноги, гасит ограничение вылета — то есть
        /// опорная стопа скользит.
        ///
        /// Обычно обе ноги одновременно в переносе быть не могут: персонаж не подпрыгивает
        /// на каждом шаге. Но на бегу фаза полёта нормальна, и отставшей стопе разрешается
        /// пойти в перенос, не дожидаясь очереди.
        /// </remarks>
        private static bool TryStartStep(
            ref Foot foot,
            Foot other,
            float3 home,
            float sideSign,
            float3 root,
            quaternion rotation,
            float3 velocity,
            float bodyYaw,
            float turnRate,
            float3 hip,
            in CharacterProportions body,
            float swingSeconds,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            if (foot.Mode == FootMode.Stepping)
                return false;

            // Стопа, вышедшая за длину ноги, шагает немедленно — мимо запрета на частый шаг
            // и мимо очереди за соседкой. Иначе её начинает тащить ограничением вылета,
            // и это выглядит как опорная нога, скользящая по земле со скоростью тела.
            bool isOutOfReach = IsOutOfReach(foot, hip, rotation, body);

            if (isOutOfReach == false && foot.SinceStep < 2f / math.max(settings.Legs.MaxStepsPerSecond, math.EPSILON))
                return false;

            float drift = math.distance(foot.Position, home);
            float yawDrift = math.abs(FootStepper.WrappedAngle(bodyYaw - foot.Yaw));
            float reach = FootStepper.StepReachOf(home, velocity, root, rotation, body);
            float halfStep = FootStepper.HalfStepLengthOf(math.length(new float3(velocity.x, 0f, velocity.z)), reach, body, settings);

            bool hasDrifted = drift > halfStep;
            bool hasTurned = yawDrift > math.radians(settings.Legs.MaxFootYawDrift);

            if (hasDrifted == false && hasTurned == false)
                return false;

            // Обе ноги в переносе разом — это фаза полёта, и она бывает только на бегу.
            // Признак бега здесь не скорость в метрах, а то, что шаг упёрся в анатомический
            // предел: пока нога успевает шагать нужной длиной, двойная опора обязана быть.
            bool isOutrunningTheLegs = halfStep >= FootStepper.UsableStepReachOf(reach, settings) - math.EPSILON;
            bool isFarBehind = isOutrunningTheLegs && drift > halfStep * settings.Legs.FlightThresholdShare;

            if (other.Mode == FootMode.Stepping && isFarBehind == false && isOutOfReach == false)
                return false;

            foot.SwingFrom = foot.Rendered;
            foot.SwingFromYaw = foot.RenderedYaw;
            foot.SwingFromPitch = foot.Pitch;
            foot.IsLanding = false;
            foot.SwingTo = FootStepper.StepTargetOf(world, home, velocity, root, rotation, other.Position, sideSign, true, body, swingSeconds, settings);
            foot.SwingToYaw = PlantYawOf(bodyYaw, turnRate, settings);
            foot.SwingSeconds = swingSeconds;
            foot.ArcHeight = settings.Legs.SwingArcHeight;
            foot.Phase = 0f;
            foot.Mode = FootMode.Stepping;

            return true;
        }

        /// <summary>Вышла ли логическая точка опоры за достижимую длину ноги.</summary>
        /// <summary>Достала ли нога до своего предела так, что отрисовку уже подтягивает.</summary>
        /// <remarks>
        /// Меряется тем же ограничением, каким правится отрисовка, а не расстоянием до таза.
        /// Разница между ними и была причиной проскальзывания на стрейфе: сфера длины ноги
        /// ещё не нарушена, а поперечный вылет уже съел весь продольный запас
        /// (<c>forwardBudget = sqrt(horizontal² - lateral²)</c>), и стопу тянет вперёд рывком —
        /// у корня квадратного возле нуля производная бесконечна. Порог в сантиметр нужен
        /// затем, что подтягивание на доли миллиметра идёт почти всегда и шагать от него
        /// значит мельтешить.
        /// </remarks>
        private static bool IsOutOfReach(Foot foot, float3 hip, quaternion rotation, in CharacterProportions body)
        {
            const float ALLOWED_PULL = 0.01f;

            float3 constrained = FootStepper.ConstrainedToJoint(
                foot.Position,
                hip,
                rotation,
                body.LegReach,
                body.FootClearance,
                body.StanceHalfWidth);

            return math.distance(constrained, foot.Position) > ALLOWED_PULL;
        }

        /// <summary>
        /// Курс, с которым стопа встанет: курс корпуса плюс небольшой доворот в сторону
        /// разворота.
        /// </summary>
        private static float PlantYawOf(float bodyYaw, float turnRate, CharacterAnimationSettings settings)
        {
            float lead = turnRate * settings.Legs.FootTurnLeadSeconds;
            float limit = math.radians(settings.Legs.MaxFootYawOffsetDegrees);

            return bodyYaw + math.clamp(lead, -limit, limit);
        }

        private static void Render(ref Foot foot)
        {
            if (foot.Mode != FootMode.Stepping)
            {
                foot.Rendered = foot.Position;
                foot.RenderedYaw = foot.Yaw;

                return;
            }

            foot.Rendered = FootStepper.SwingPositionOf(foot.SwingFrom, foot.SwingTo, foot.Phase, foot.ArcHeight);
            foot.RenderedYaw = foot.SwingFromYaw + FootStepper.WrappedAngle(foot.SwingToYaw - foot.SwingFromYaw) * math.saturate(foot.Phase);
        }

        /// <summary>
        /// Доворачивает носок к нужному углу: вниз в воздухе и на отталкивании, в ноль
        /// на опоре.
        /// </summary>
        private static void ApplyPitch(ref Foot foot, float deltaTime, CharacterAnimationSettings settings)
        {
            if (foot.Mode == FootMode.Stepping)
            {
                // Напрямую, без сглаживания: перенос идёт две-шесть тиков, и сглаживание
                // за это время до нужного угла просто не доходит — перекат выглядел вялым.
                //
                // Приземление разворачивает носок из воздушного угла в плоскую стопу одним
                // движением. Отталкивание тут накладывать нельзя: стопа приходит из воздуха
                // уже с опущенным носком, и угол отталкивания сначала дёргает её вверх,
                // а потом опускает — два движения вместо одного.
                foot.Pitch = foot.IsLanding
                    ? math.lerp(foot.SwingFromPitch, 0f, math.saturate(foot.Phase))
                    : math.radians(settings.Legs.PushOffPitchDegrees) * (1f - math.saturate(foot.Phase));

                return;
            }

            float desired = foot.Mode == FootMode.Chasing ? math.radians(settings.Legs.AirToePitchDegrees) : 0f;

            foot.Pitch = FootStepper.SmoothedAngleTowards(foot.Pitch, desired, deltaTime, settings.Legs.PitchTimeConstant);
        }

        /// <summary>Прокручивает фазу походки по уже выбранному линейному или угловому периоду.</summary>
        private void AdvanceGaitPhase(float gaitPeriod, float deltaTime)
        {
            float phaseDelta = deltaTime / math.max(gaitPeriod, math.EPSILON);

            _gaitPhase += phaseDelta;
            _stepPhaseProgress = math.min(_stepPhaseProgress + phaseDelta, 1f);

            if (_gaitPhase >= 1f)
                _gaitPhase -= math.floor(_gaitPhase);
        }

        /// <summary>Начинает общий цикл с ноги, соответствующей направлению движения.</summary>
        private void BeginStepSequence(FootSide leadingSide)
        {
            _nextStepSide = leadingSide;
            _stepPhaseProgress = 1f;
            _hasStepSequence = true;
        }

        /// <summary>
        /// Выбирает ведущую ногу: для приставного шага — сторону движения, для продольного
        /// движения — левую как стабильное начало цикла.
        /// </summary>
        private static FootSide LeadingSideOf(float3 velocity, quaternion rotation)
        {
            float3 local = math.mul(math.inverse(rotation), new float3(velocity.x, 0f, velocity.z));

            if (math.abs(local.x) > math.abs(local.z))
                return local.x >= 0f ? FootSide.Right : FootSide.Left;

            return FootSide.Left;
        }

        private void ResetStepSequence()
        {
            _gaitPhase = 0f;
            _stepPhaseProgress = 1f;
            _nextStepSide = FootSide.Left;
            _hasStepSequence = false;
        }

        private void Remember(float3 root, float bodyYaw)
        {
            _previousRoot = root;
            _previousBodyYaw = bodyYaw;
        }

        /// <summary>Что стопа делает в этом кадре.</summary>
        private enum FootMode
        {
            /// <summary>Стоит на земле. Точка не меняется вообще.</summary>
            Planted = 0,

            /// <summary>Идёт по дуге в найденную цель за отведённое время.</summary>
            Stepping = 1,

            /// <summary>Сглаженно тянется к желаемой точке: воздух и приземление.</summary>
            Chasing = 2
        }

        /// <summary>Какая нога владеет следующим отрывом общей фазы походки.</summary>
        private enum FootSide
        {
            Left = 0,
            Right = 1
        }

        /// <summary>Одна стопа: где стоит, куда переносится и насколько перенос прошёл.</summary>
        private struct Foot
        {
            /// <summary>Точка, в которой стопа стоит. Пока нога опорная, не меняется вовсе.</summary>
            public float3 Position;

            public float3 SwingFrom;

            public float3 SwingTo;

            public float SwingFromYaw;

            public float SwingToYaw;

            /// <summary>Длительность текущего переноса: считается от скорости тела.</summary>
            public float SwingSeconds;

            /// <summary>Высота дуги текущего переноса. У приземления нулевая.</summary>
            public float ArcHeight;

            /// <summary>Доля пройденного переноса.</summary>
            public float Phase;

            /// <summary>Сколько прошло с последней постановки. По нему ограничена частота шагов.</summary>
            public float SinceStep;

            /// <summary>
            /// Идёт ли перенос на землю после полёта, а не обычный шаг.
            /// </summary>
            /// <remarks>
            /// Различать обязательно. У обычного шага стопа уходит с носка и приземляется
            /// плашмя — угол носка задаётся отталкиванием. У приземления носок, наоборот,
            /// приходит из воздуха уже опущенным, и накладывать на него отталкивание значит
            /// показать два движения подряд: сначала рывок на носок, потом доворот плашмя.
            /// Ровно это и было видно на приёмке.
            /// </remarks>
            public bool IsLanding;

            /// <summary>Угол носка в начале переноса. Из него приземление разворачивает стопу в плоскую.</summary>
            public float SwingFromPitch;

            /// <summary>Курс стопы, с которым она стоит.</summary>
            public float Yaw;

            public FootMode Mode;

            /// <summary>Точка для отрисовки: у опорной ноги равна <see cref="Position"/>.</summary>
            public float3 Rendered;

            /// <summary>Курс для отрисовки: у опорной ноги равен <see cref="Yaw"/>.</summary>
            public float RenderedYaw;

            /// <summary>Угол носка вниз. Сглаживается всегда, включая опорную стопу.</summary>
            public float Pitch;
        }
    }
}
