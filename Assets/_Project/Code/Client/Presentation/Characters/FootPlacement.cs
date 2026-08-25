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
    /// <b>Главное правило: опорная стопа не двигается.</b> Пока нога опорная, её точка
    /// не пересчитывается, не сглаживается и не подтягивается — она просто лежит в поле.
    /// Проскальзывание становится невозможным по построению, а не подбором чисел.
    ///
    /// <b>Триггер шага один на все случаи</b> — стопа отошла от своего «дома» дальше порога.
    /// Этим одним правилом закрываются ходьба вперёд, ходьба боком, поворот на месте
    /// и скачок после коррекции предсказания.
    /// </remarks>
    public sealed class FootPlacement
    {
        private const float PLANTED = -1f;

        private Foot _left;
        private Foot _right;
        private float3 _previousRoot;
        private bool _isInitialized;
        private bool _wasAirborne;

        /// <summary>Точка щиколотки левой стопы, которую надо нарисовать в этом кадре.</summary>
        public float3 LeftFoot => _left.Rendered;

        /// <summary>Точка щиколотки правой стопы, которую надо нарисовать в этом кадре.</summary>
        public float3 RightFoot => _right.Rendered;

        /// <summary>Нет ли опоры под обеими стопами: в этом состоянии шага не бывает.</summary>
        public bool IsAirborne => _wasAirborne;

        /// <summary>Идёт ли перенос хотя бы одной стопы.</summary>
        public bool IsStepping => _left.Phase >= 0f || _right.Phase >= 0f;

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
            bool isTeleport = math.length(shift) > settings.TeleportThreshold;

            _previousRoot = root;

            float3 homeLeft = HomeOf(root, rotation, -settings.StanceHalfWidth, ankleHeight, world, settings, out bool hasGroundLeft);
            float3 homeRight = HomeOf(root, rotation, settings.StanceHalfWidth, ankleHeight, world, settings, out bool hasGroundRight);

            if (_isInitialized == false || isTeleport)
            {
                _isInitialized = true;
                _wasAirborne = false;

                Plant(ref _left, homeLeft);
                Plant(ref _right, homeRight);

                return;
            }

            if (hasGroundLeft == false && hasGroundRight == false)
            {
                Tuck(ref _left, homeLeft, settings);
                Tuck(ref _right, homeRight, settings);

                _wasAirborne = true;

                return;
            }

            // Приземление: обе стопы встают немедленно, без переноса. Иначе персонаж после
            // прыжка секунду доносит ноги до земли, стоя на воздухе.
            if (_wasAirborne)
            {
                _wasAirborne = false;

                Plant(ref _left, homeLeft);
                Plant(ref _right, homeRight);

                return;
            }

            float3 velocity = deltaTime > 0f ? shift / deltaTime : float3.zero;

            Advance(ref _left, deltaTime, settings);
            Advance(ref _right, deltaTime, settings);

            TryStartSwing(ref _left, _right, homeLeft, velocity, ankleHeight, world, settings);
            TryStartSwing(ref _right, _left, homeRight, velocity, ankleHeight, world, settings);

            Render(ref _left, settings);
            Render(ref _right, settings);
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

        private static void Plant(ref Foot foot, float3 point)
        {
            foot.Position = point;
            foot.Rendered = point;
            foot.Phase = PLANTED;
        }

        /// <remarks>
        /// В воздухе стопы держатся у дома и слегка поджимаются: без поджатия персонаж
        /// в прыжке выглядит висящим на выпрямленных ногах.
        /// </remarks>
        private static void Tuck(ref Foot foot, float3 home, CharacterAnimationSettings settings)
        {
            foot.Position = home;
            foot.Phase = PLANTED;
            foot.Rendered = home + new float3(0f, settings.AirTuck, 0f);
        }

        private static void Advance(ref Foot foot, float deltaTime, CharacterAnimationSettings settings)
        {
            if (foot.Phase < 0f)
                return;

            foot.Phase += deltaTime / FootStepper.SwingSecondsOf(settings);

            if (foot.Phase < 1f)
                return;

            Plant(ref foot, foot.SwingTo);
        }

        /// <remarks>
        /// Обе ноги одновременно в переносе быть не могут: персонаж не прыгает при каждом
        /// шаге. Единственное исключение — воздух, и там переноса нет вообще.
        /// </remarks>
        private static void TryStartSwing(
            ref Foot foot,
            Foot other,
            float3 home,
            float3 velocity,
            float ankleHeight,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            if (foot.Phase >= 0f || other.Phase >= 0f)
                return;

            if (math.distance(foot.Position, home) <= settings.StepThreshold)
                return;

            foot.SwingFrom = foot.Position;
            foot.SwingTo = FootStepper.StepTargetOf(world, home, velocity, ankleHeight, settings);
            foot.Phase = 0f;
        }

        private static void Render(ref Foot foot, CharacterAnimationSettings settings)
        {
            if (foot.Phase < 0f)
            {
                foot.Rendered = foot.Position;

                return;
            }

            foot.Rendered = FootStepper.SwingPositionOf(foot.SwingFrom, foot.SwingTo, foot.Phase, settings.SwingArcHeight);
        }

        /// <summary>Одна стопа: где стоит, куда переносится и насколько перенос прошёл.</summary>
        private struct Foot
        {
            /// <summary>Точка, в которой стопа стоит. Пока нога опорная, не меняется вовсе.</summary>
            public float3 Position;

            public float3 SwingFrom;

            public float3 SwingTo;

            /// <summary>Доля пройденного переноса, либо отрицательное значение — нога опорная.</summary>
            public float Phase;

            /// <summary>Точка для отрисовки: у опорной ноги равна <see cref="Position"/>.</summary>
            public float3 Rendered;
        }
    }
}
