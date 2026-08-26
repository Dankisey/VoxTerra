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
    /// <b>Три режима на стопу.</b> Опорная стоит намертво. В переносе идёт по дуге за
    /// отведённое время и в конце встаёт точно в цель. В режиме догона (воздух, приземление)
    /// сглаженно тянется к желаемой точке — этим убраны скачки при отрыве от земли и при
    /// касании, где стопа раньше телепортировалась.
    ///
    /// <b>Триггеров шага два.</b> Стопа отошла от своего «дома» дальше порога — этим
    /// закрываются ходьба вперёд, ходьба боком и скачок после коррекции предсказания. Либо
    /// корпус развернулся дальше предела относительно курса стопы — это про разворот
    /// на месте, где расстояние до дома почти не меняется, а стоять на месте нельзя.
    /// </remarks>
    public sealed class FootPlacement
    {
        private Foot _left;
        private Foot _right;
        private float3 _previousRoot;
        private float _previousBodyYaw;
        private float _gaitPhase;
        private float3 _bodyVelocity;
        private float3 _leftHome;
        private float3 _rightHome;
        private bool _isInitialized;
        private bool _wasAirborne;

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
        /// и крен корпуса — от той же фазы. Между шагами она едет сама по заданной частоте,
        /// а на каждом отрыве защёлкивается — так она остаётся привязанной к настоящим шагам,
        /// а не живёт своей жизнью.
        /// </remarks>
        public float GaitPhase => _gaitPhase;

        /// <summary>Скорость видимого тела, посчитанная по смещению корня за кадр.</summary>
        /// <remarks>
        /// Берётся отсюда, а не из компонентов сущности, ровно по той же причине, по которой
        /// шагатель считает от сглаженного объекта: вторичное движение обязано отвечать тому,
        /// что видно на экране, а не тому, что посчитала симуляция.
        /// </remarks>
        public float3 BodyVelocity => _bodyVelocity;

        /// <summary>Нет ли опоры под обеими стопами.</summary>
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

        /// <summary>
        /// Считает один кадр постановки. Корень — ступни персонажа, поворот — курс корпуса.
        /// </summary>
        public void Update(
            float3 root,
            quaternion rotation,
            float ankleHeight,
            float deltaTime,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            float3 shift = root - _previousRoot;
            float bodyYaw = YawOf(rotation);
            bool isTeleport = math.length(shift) > settings.TeleportThreshold;

            float3 homeLeft = HomeOf(root, rotation, -settings.StanceHalfWidth, ankleHeight, world, settings);
            float3 homeRight = HomeOf(root, rotation, settings.StanceHalfWidth, ankleHeight, world, settings);

            _leftHome = homeLeft;
            _rightHome = homeRight;

            if (_isInitialized == false || isTeleport)
            {
                _isInitialized = true;
                _wasAirborne = false;

                Plant(ref _left, homeLeft, bodyYaw);
                Plant(ref _right, homeRight, bodyYaw);

                _left.Pitch = 0f;
                _right.Pitch = 0f;

                Remember(root, bodyYaw);

                return;
            }

            float3 velocity = deltaTime > 0f ? shift / deltaTime : float3.zero;

            _bodyVelocity = velocity;

            float turnRate = deltaTime > 0f ? FootStepper.WrappedAngle(bodyYaw - _previousBodyYaw) / deltaTime : 0f;

            Remember(root, bodyYaw);

            float bodySpeed = math.length(new float3(velocity.x, 0f, velocity.z));
            float swingSeconds = FootStepper.SwingSecondsOf(settings);

            if (FootStepper.HasGroundUnder(world, root, settings) == false)
            {
                _wasAirborne = true;

                Chase(ref _left, AirTargetOf(homeLeft, root, settings), bodyYaw, deltaTime, settings);
                Chase(ref _right, AirTargetOf(homeRight, root, settings), bodyYaw, deltaTime, settings);

                ApplyPitch(ref _left, deltaTime, settings);
                ApplyPitch(ref _right, deltaTime, settings);

                return;
            }

            // Приземление: стопы доезжают до земли переносом, а не догоном, и режим воздуха
            // снимается сразу. Раньше он снимался по близости стопы к дому — а на бегу дом
            // убегает быстрее, чем догон его закрывает, и шагатель оставался в догоне
            // навсегда. Снаружи это выглядело так: после прыжка ноги перестают шагать.
            if (_wasAirborne)
            {
                _wasAirborne = false;

                StartLanding(ref _left, homeLeft, bodyYaw, swingSeconds, settings);
                StartLanding(ref _right, homeRight, bodyYaw, swingSeconds, settings);
            }

            Advance(ref _left, deltaTime, settings);
            Advance(ref _right, deltaTime, settings);

            AdvanceGaitPhase(deltaTime, settings);

            bool wasLeftStepping = _left.Mode == FootMode.Stepping;
            bool wasRightStepping = _right.Mode == FootMode.Stepping;

            TryStartStep(ref _left, _right, homeLeft, -1f, root, rotation, velocity, bodyYaw, turnRate, ankleHeight, swingSeconds, world, settings);
            TryStartStep(ref _right, _left, homeRight, 1f, root, rotation, velocity, bodyYaw, turnRate, ankleHeight, swingSeconds, world, settings);

            if (wasLeftStepping == false && _left.Mode == FootMode.Stepping)
                _gaitPhase = 0f;
            else if (wasRightStepping == false && _right.Mode == FootMode.Stepping)
                _gaitPhase = 0.5f;

            Render(ref _left, settings);
            Render(ref _right, settings);

            ApplyPitch(ref _left, deltaTime, settings);
            ApplyPitch(ref _right, deltaTime, settings);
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
            float ankleHeight,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            float3 home = root + math.mul(rotation, new float3(sideOffset, 0f, 0f));

            home.y = FootStepper.SupportedGroundOf(world, root, home, settings) + ankleHeight;

            return home;
        }

        private static float3 TuckOf(float3 home, CharacterAnimationSettings settings)
        {
            return home + new float3(0f, settings.AirTuck, 0f);
        }

        /// <summary>Желаемая точка стопы в воздухе: дом с поджатием и не дальше предела от тела.</summary>
        private static float3 AirTargetOf(float3 home, float3 root, CharacterAnimationSettings settings)
        {
            return FootStepper.ClampedToBody(TuckOf(home, settings), root, settings.MaxAirFootDistance);
        }

        private static void Plant(ref Foot foot, float3 point, float yaw)
        {
            foot.Position = point;
            foot.Rendered = point;
            foot.Yaw = yaw;
            foot.RenderedYaw = yaw;
            foot.Mode = FootMode.Planted;
        }

        /// <summary>
        /// Заводит перенос стопы на землю после полёта.
        /// </summary>
        /// <remarks>
        /// Переносом, а не догоном: перенос кончается точной постановкой, и после него машина
        /// возвращается к обычному шагу. Дуги у этого переноса нет — стопа идёт вниз, и подъём
        /// по дороге читался бы как лишний подскок.
        /// </remarks>
        private static void StartLanding(ref Foot foot, float3 home, float bodyYaw, float swingSeconds, CharacterAnimationSettings settings)
        {
            foot.SwingFrom = foot.Rendered;
            foot.SwingFromYaw = foot.RenderedYaw;
            foot.SwingTo = home;
            foot.SwingToYaw = bodyYaw;
            foot.SwingSeconds = swingSeconds;
            foot.ArcHeight = 0f;
            foot.Phase = 0f;
            foot.Mode = FootMode.Stepping;
        }

        /// <remarks>
        /// В воздухе стопы держатся у дома и слегка поджимаются: без поджатия персонаж
        /// в прыжке выглядит висящим на выпрямленных ногах. Догон сглаженный, поэтому отрыв
        /// от земли больше не выглядит рывком стоп к телу.
        /// </remarks>
        private static void Chase(ref Foot foot, float3 desired, float bodyYaw, float deltaTime, CharacterAnimationSettings settings)
        {
            foot.Mode = FootMode.Chasing;
            foot.Rendered = FootStepper.SmoothedTowards(foot.Rendered, desired, deltaTime, settings.ChaseTimeConstant);
            foot.RenderedYaw = FootStepper.SmoothedAngleTowards(foot.RenderedYaw, bodyYaw, deltaTime, settings.ChaseTimeConstant);
            foot.Position = foot.Rendered;
            foot.Yaw = foot.RenderedYaw;
        }

        private static void Advance(ref Foot foot, float deltaTime, CharacterAnimationSettings settings)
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
        /// Обычно обе ноги одновременно в переносе быть не могут: персонаж не подпрыгивает
        /// на каждом шаге. Но на бегу фаза полёта нормальна, и отставшей стопе разрешается
        /// пойти в перенос, не дожидаясь очереди, — иначе она стоит и растягивается за телом.
        /// </remarks>
        private static void TryStartStep(
            ref Foot foot,
            Foot other,
            float3 home,
            float sideSign,
            float3 root,
            quaternion rotation,
            float3 velocity,
            float bodyYaw,
            float turnRate,
            float ankleHeight,
            float swingSeconds,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            if (foot.Mode == FootMode.Stepping)
                return;

            float drift = math.distance(foot.Position, home);
            float yawDrift = math.abs(FootStepper.WrappedAngle(bodyYaw - foot.Yaw));
            float halfStep = FootStepper.HalfStepLengthOf(math.length(new float3(velocity.x, 0f, velocity.z)), settings);

            bool hasDrifted = drift > halfStep;
            bool hasTurned = yawDrift > math.radians(settings.MaxFootYawDrift);

            if (hasDrifted == false && hasTurned == false)
                return;

            bool isFarBehind = drift > halfStep * settings.FlightThresholdShare;

            if (other.Mode == FootMode.Stepping && isFarBehind == false)
                return;

            foot.SwingFrom = foot.Rendered;
            foot.SwingFromYaw = foot.RenderedYaw;
            foot.SwingTo = FootStepper.StepTargetOf(world, home, velocity, root, rotation, sideSign, ankleHeight, swingSeconds, settings);
            foot.SwingToYaw = PlantYawOf(bodyYaw, turnRate, settings);
            foot.SwingSeconds = swingSeconds;
            foot.ArcHeight = settings.SwingArcHeight;
            foot.Phase = 0f;
            foot.Mode = FootMode.Stepping;
        }

        /// <summary>
        /// Курс, с которым стопа встанет: курс корпуса плюс небольшой доворот в сторону
        /// разворота.
        /// </summary>
        /// <remarks>
        /// Доворот по скорости разворота корпуса читается как «персонаж собирается повернуть».
        /// Без него стопа, поставленная строго по курсу, при развороте выглядит приклеенной
        /// к телу.
        /// </remarks>
        private static float PlantYawOf(float bodyYaw, float turnRate, CharacterAnimationSettings settings)
        {
            float lead = turnRate * settings.FootTurnLeadSeconds;
            float limit = math.radians(settings.MaxFootYawOffsetDegrees);

            return bodyYaw + math.clamp(lead, -limit, limit);
        }

        private static void Render(ref Foot foot, CharacterAnimationSettings settings)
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
        /// <remarks>
        /// Сглаживается всегда и в любом режиме, включая опорную стопу, — иначе возврат
        /// носка при приземлении был бы мгновенным, а просили именно мягкий. Позиция опорной
        /// стопы при этом остаётся точной: сглаживается только угол.
        ///
        /// На отталкивании угол наибольший в момент отрыва и сходит к нулю к постановке:
        /// стопа уходит в перенос «с носка» и приземляется плашмя.
        /// </remarks>
        private static void ApplyPitch(ref Foot foot, float deltaTime, CharacterAnimationSettings settings)
        {
            if (foot.Mode == FootMode.Stepping)
            {
                // Напрямую, без сглаживания: перенос идёт две-шесть тиков, и сглаживание
                // за это время до нужного угла просто не доходит — перекат выглядел вялым.
                foot.Pitch = math.radians(settings.PushOffPitchDegrees) * (1f - math.saturate(foot.Phase));

                return;
            }

            float desired = foot.Mode == FootMode.Chasing ? math.radians(settings.AirToePitchDegrees) : 0f;

            foot.Pitch = FootStepper.SmoothedAngleTowards(foot.Pitch, desired, deltaTime, settings.PitchTimeConstant);
        }

        /// <summary>Прокручивает фазу походки по заданной частоте шагов.</summary>
        private void AdvanceGaitPhase(float deltaTime, CharacterAnimationSettings settings)
        {
            _gaitPhase += deltaTime / FootStepper.StepPeriodOf(settings);

            if (_gaitPhase >= 1f)
                _gaitPhase -= math.floor(_gaitPhase);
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
