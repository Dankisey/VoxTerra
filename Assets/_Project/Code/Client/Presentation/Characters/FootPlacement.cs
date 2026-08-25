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

        /// <summary>Нет ли опоры под обеими стопами.</summary>
        public bool IsAirborne => _wasAirborne;

        /// <summary>Идёт ли перенос хотя бы одной стопы.</summary>
        public bool IsStepping => _left.Mode == FootMode.Stepping || _right.Mode == FootMode.Stepping;

        /// <summary>Стоит ли левая стопа на земле, то есть не двигается вовсе.</summary>
        public bool IsLeftPlanted => _left.Mode == FootMode.Planted;

        /// <summary>Стоит ли правая стопа на земле, то есть не двигается вовсе.</summary>
        public bool IsRightPlanted => _right.Mode == FootMode.Planted;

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

            float3 homeLeft = HomeOf(root, rotation, -settings.StanceHalfWidth, ankleHeight, world, settings, out bool hasGroundLeft);
            float3 homeRight = HomeOf(root, rotation, settings.StanceHalfWidth, ankleHeight, world, settings, out bool hasGroundRight);

            if (_isInitialized == false || isTeleport)
            {
                _isInitialized = true;
                _wasAirborne = false;

                Plant(ref _left, homeLeft, bodyYaw);
                Plant(ref _right, homeRight, bodyYaw);

                Remember(root, bodyYaw);

                return;
            }

            float3 velocity = deltaTime > 0f ? shift / deltaTime : float3.zero;
            float turnRate = deltaTime > 0f ? FootStepper.WrappedAngle(bodyYaw - _previousBodyYaw) / deltaTime : 0f;

            Remember(root, bodyYaw);

            if (hasGroundLeft == false && hasGroundRight == false)
            {
                _wasAirborne = true;

                Chase(ref _left, TuckOf(homeLeft, settings), bodyYaw, deltaTime, settings);
                Chase(ref _right, TuckOf(homeRight, settings), bodyYaw, deltaTime, settings);

                return;
            }

            // Приземление: стопы не прыгают на землю, а сглаженно доезжают до неё и там
            // встают. Скачок к полу при касании был самым заметным изъяном первой версии.
            if (_wasAirborne)
            {
                bool leftLanded = ChaseAndPlant(ref _left, homeLeft, bodyYaw, deltaTime, settings);
                bool rightLanded = ChaseAndPlant(ref _right, homeRight, bodyYaw, deltaTime, settings);

                if (leftLanded && rightLanded)
                    _wasAirborne = false;

                return;
            }

            Advance(ref _left, deltaTime, settings);
            Advance(ref _right, deltaTime, settings);

            float bodySpeed = math.length(new float3(velocity.x, 0f, velocity.z));
            float swingSeconds = FootStepper.SwingSecondsOf(bodySpeed, settings);

            TryStartStep(ref _left, _right, homeLeft, -1f, root, rotation, velocity, bodyYaw, turnRate, ankleHeight, swingSeconds, world, settings);
            TryStartStep(ref _right, _left, homeRight, 1f, root, rotation, velocity, bodyYaw, turnRate, ankleHeight, swingSeconds, world, settings);

            Render(ref _left, settings);
            Render(ref _right, settings);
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
            CharacterAnimationSettings settings,
            out bool hasGround)
        {
            float3 home = root + math.mul(rotation, new float3(sideOffset, 0f, 0f));

            hasGround = FootStepper.TryFindGround(world, home, settings.GroundProbeUp, settings.GroundProbeDown, out float groundHeight);

            if (hasGround)
                home.y = groundHeight + ankleHeight;
            else
                home.y = root.y + ankleHeight;

            return home;
        }

        private static float3 TuckOf(float3 home, CharacterAnimationSettings settings)
        {
            return home + new float3(0f, settings.AirTuck, 0f);
        }

        private static void Plant(ref Foot foot, float3 point, float yaw)
        {
            foot.Position = point;
            foot.Rendered = point;
            foot.Yaw = yaw;
            foot.RenderedYaw = yaw;
            foot.Mode = FootMode.Planted;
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

        /// <summary>Догоняет точку на земле и встаёт в неё, когда подошёл достаточно близко.</summary>
        private static bool ChaseAndPlant(ref Foot foot, float3 home, float bodyYaw, float deltaTime, CharacterAnimationSettings settings)
        {
            Chase(ref foot, home, bodyYaw, deltaTime, settings);

            if (math.distance(foot.Rendered, home) > settings.PlantEpsilon)
                return false;

            Plant(ref foot, home, bodyYaw);

            return true;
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

            bool hasDrifted = drift > settings.StepThreshold;
            bool hasTurned = yawDrift > math.radians(settings.MaxFootYawDrift);

            if (hasDrifted == false && hasTurned == false)
                return;

            bool isFarBehind = drift > settings.StepThreshold * settings.FlightThresholdShare;

            if (other.Mode == FootMode.Stepping && isFarBehind == false)
                return;

            foot.SwingFrom = foot.Rendered;
            foot.SwingFromYaw = foot.RenderedYaw;
            foot.SwingTo = FootStepper.StepTargetOf(world, home, velocity, root, rotation, sideSign, ankleHeight, swingSeconds, settings);
            foot.SwingToYaw = PlantYawOf(bodyYaw, turnRate, settings);
            foot.SwingSeconds = swingSeconds;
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

            foot.Rendered = FootStepper.SwingPositionOf(foot.SwingFrom, foot.SwingTo, foot.Phase, settings.SwingArcHeight);
            foot.RenderedYaw = foot.SwingFromYaw + FootStepper.WrappedAngle(foot.SwingToYaw - foot.SwingFromYaw) * math.saturate(foot.Phase);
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

            /// <summary>Доля пройденного переноса.</summary>
            public float Phase;

            /// <summary>Курс стопы, с которым она стоит.</summary>
            public float Yaw;

            public FootMode Mode;

            /// <summary>Точка для отрисовки: у опорной ноги равна <see cref="Position"/>.</summary>
            public float3 Rendered;

            /// <summary>Курс для отрисовки: у опорной ноги равен <see cref="Yaw"/>.</summary>
            public float RenderedYaw;
        }
    }
}
