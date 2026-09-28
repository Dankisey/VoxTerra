using _Project.Code.Shared.Gameplay.Features.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Movement
{
    /// <summary>
    /// Разворот корпуса по углу взгляда: мёртвая зона, предел за тик, направление рывка.
    /// </summary>
    /// <remarks>
    /// Функция без состояния и без мира, поэтому проверяется напрямую, без сцены и сущностей.
    /// Проверять её стоит именно тестом: и слишком маленькая мёртвая зона, и слишком большой
    /// предел за тик дают не ошибку, а неприятное управление, которое потом объясняют
    /// «так ощущается».
    ///
    /// Углы здесь везде <b>не свёрнуты</b> в один оборот, и это не мелочь: именно на свёртке
    /// корпус разворачивался не в ту сторону при рывке больше полуоборота.
    /// </remarks>
    [TestFixture]
    public sealed class LookTurnTests
    {
        private const float DEAD_ZONE_DEGREES = 45f;
        private const float MAX_TURN_DEGREES = 12f;
        private const float CATCH_UP_SHARE = 0.25f;
        private const float TOLERANCE_DEGREES = 0.01f;

        private MovementSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<MovementSettings>();

            SetPrivate("_standingTurnDeadZoneDegrees", DEAD_ZONE_DEGREES);
            SetPrivate("_standingMaxTurnDegreesPerTick", MAX_TURN_DEGREES);
            SetPrivate("_standingTurnCatchUpShare", CATCH_UP_SHARE);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void LookInsideDeadZone_KeepsCourse()
        {
            float turned = Turn(0f, DEAD_ZONE_DEGREES - 1f);

            Assert.AreEqual(0f, turned, TOLERANCE_DEGREES);
        }

        /// <remarks>
        /// Проверяются точки по обе стороны от границы, а не сама граница: ровно на ней
        /// исход решает округление float, и тест на это утверждал бы точность, а не замысел.
        /// </remarks>
        [Test]
        public void DeadZoneEdge_SeparatesStandingFromTurning()
        {
            const float MARGIN_DEGREES = 0.1f;

            Assert.AreEqual(0f, Turn(0f, DEAD_ZONE_DEGREES - MARGIN_DEGREES), TOLERANCE_DEGREES, "внутри зоны корпус стоит");
            Assert.AreEqual(MAX_TURN_DEGREES, Turn(0f, DEAD_ZONE_DEGREES + MARGIN_DEGREES), TOLERANCE_DEGREES, "за зоной корпус идёт");
        }

        [Test]
        public void LookOutsideDeadZone_TurnsByLimit()
        {
            Assert.AreEqual(MAX_TURN_DEGREES, Turn(0f, 90f), TOLERANCE_DEGREES);
            Assert.AreEqual(-MAX_TURN_DEGREES, Turn(0f, -90f), TOLERANCE_DEGREES);
        }

        /// <remarks>
        /// Тот самый баг, который поймал пользователь: рывок мыши влево больше полуоборота.
        /// Свёрнутая разница дала бы короткую дугу и увела корпус <b>вправо</b> — то есть
        /// в сторону, противоположную движению мыши.
        /// </remarks>
        [Test]
        public void FlickBeyondHalfTurn_KeepsTheDirectionOfTheFlick()
        {
            Assert.Less(Turn(0f, -200f), 0f, "рывок влево — корпус влево");
            Assert.Greater(Turn(0f, 200f), 0f, "рывок вправо — корпус вправо");
        }

        /// <remarks>
        /// Крайний случай той же природы: полный оборот и ещё немного. Свёртка сделала бы
        /// из 370° влево десять градусов вправо, то есть корпус вообще не тронулся бы,
        /// оставшись внутри мёртвой зоны.
        /// </remarks>
        [Test]
        public void FullTurnFlick_MovesTheBody()
        {
            Assert.Less(Turn(0f, -370f), 0f);
        }

        /// <remarks>
        /// Догон: за полуоборотом корпус отрабатывает долю отставания за тик, а не ровный
        /// предел. Без этого рывок на три оборота отрабатывался бы три секунды — 1080
        /// градусов по 12 за тик.
        /// </remarks>
        [Test]
        public void FlickBeyondHalfTurn_TurnsByTheCatchUpShare()
        {
            const float LOOK_DEGREES = 360f;

            Assert.AreEqual(LOOK_DEGREES * CATCH_UP_SHARE, Turn(0f, LOOK_DEGREES), TOLERANCE_DEGREES);
        }

        /// <remarks>
        /// Три оборота — заведомо больше, чем даёт живая мышь, и всё равно должны закрыться
        /// за секунду. Без догона это три секунды: 1080 градусов по 12 за тик.
        /// </remarks>
        [Test]
        public void ThreeTurnFlick_SettlesWithinASecond()
        {
            const float LOOK_DEGREES = 3f * 360f;
            const int TICKS_IN_SECOND = 30;

            float bodyDegrees = 0f;

            for (int tick = 0; tick < TICKS_IN_SECOND; tick++)
                bodyDegrees = Turn(bodyDegrees, LOOK_DEGREES);

            Assert.LessOrEqual(LOOK_DEGREES - bodyDegrees, DEAD_ZONE_DEGREES + TOLERANCE_DEGREES);
        }

        /// <remarks>
        /// Внутри полуоборота догон не работает и работать не должен: обычный разворот
        /// обязан идти ровным пределом за тик, иначе крутить мышью станет неприятно.
        /// </remarks>
        [Test]
        public void FlickWithinHalfTurn_TurnsAtTheSteadyLimit()
        {
            Assert.AreEqual(MAX_TURN_DEGREES, Turn(0f, 179f), TOLERANCE_DEGREES);
        }

        /// <remarks>
        /// Тот же случай из плана: рывок взгляда на полуоборот. Пройти надо 180 минус
        /// мёртвая зона, то есть 135 градусов по 12 за тик — двенадцать тиков, последний
        /// неполный.
        /// </remarks>
        [Test]
        public void HalfTurnFlick_SettlesInPredictableTickCount()
        {
            const float LOOK_DEGREES = 180f;

            float bodyDegrees = 0f;
            int expectedTicks = (int)math.ceil((LOOK_DEGREES - DEAD_ZONE_DEGREES) / MAX_TURN_DEGREES);

            for (int tick = 0; tick < expectedTicks; tick++)
            {
                float next = Turn(bodyDegrees, LOOK_DEGREES);

                Assert.LessOrEqual(math.abs(next - bodyDegrees), MAX_TURN_DEGREES + TOLERANCE_DEGREES, "тик " + tick);

                bodyDegrees = next;
            }

            Assert.LessOrEqual(LOOK_DEGREES - bodyDegrees, DEAD_ZONE_DEGREES + TOLERANCE_DEGREES);
        }

        [Test]
        public void Turning_NeverOvershootsTheLook()
        {
            const float LOOK_DEGREES = 50f;

            float bodyDegrees = 0f;

            for (int tick = 0; tick < 100; tick++)
            {
                bodyDegrees = Turn(bodyDegrees, LOOK_DEGREES);

                Assert.LessOrEqual(bodyDegrees, LOOK_DEGREES + TOLERANCE_DEGREES, "тик " + tick + ": корпус проскочил взгляд");
            }
        }

        /// <remarks>
        /// Поворот сущности считается из курса, а не наоборот, поэтому курс обязан
        /// доставаться из кватерниона обратно: этим мост поднимает курс у персонажа,
        /// который только что появился.
        /// </remarks>
        [Test]
        public void YawOf_ReadsTheCourseBack()
        {
            const float COURSE_DEGREES = 123f;

            quaternion rotation = quaternion.RotateY(math.radians(COURSE_DEGREES));

            Assert.AreEqual(COURSE_DEGREES, math.degrees(MovementStep.YawOf(rotation)), TOLERANCE_DEGREES);
        }

        /// <remarks>
        /// Жалоба с приёмки: «при беге тело должно сразу выравниваться по тому, куда смотрит
        /// голова, никаких зазоров». Мёртвая зона нужна стоящему персонажу и вредна идущему:
        /// бегущий боком относительно собственного взгляда читается как поломка.
        /// </remarks>
        [Test]
        public void Moving_SnapsTheBodyToTheLook()
        {
            Assert.AreEqual(30f, TurnWhileMoving(0f, 30f), TOLERANCE_DEGREES);
            Assert.AreEqual(-DEAD_ZONE_DEGREES + 1f, TurnWhileMoving(0f, -DEAD_ZONE_DEGREES + 1f), TOLERANCE_DEGREES);
            Assert.AreEqual(400f, TurnWhileMoving(0f, 400f), TOLERANCE_DEGREES, "несвёрнутый угол взгляда обязан дойти целиком");
        }

        /// <summary>Один тик разворота в градусах у стоящего персонажа.</summary>
        private float Turn(float bodyDegrees, float lookDegrees)
        {
            return TurnedBy(bodyDegrees, lookDegrees, false);
        }

        /// <summary>Тот же тик, но персонаж идёт: корпус обязан встать по взгляду сразу.</summary>
        private float TurnWhileMoving(float bodyDegrees, float lookDegrees)
        {
            return TurnedBy(bodyDegrees, lookDegrees, true);
        }

        private float TurnedBy(float bodyDegrees, float lookDegrees, bool isMoving)
        {
            float turned = MovementStep.TurnedTowardsLook(
                math.radians(bodyDegrees),
                math.radians(lookDegrees),
                isMoving,
                _settings
            );

            return math.degrees(turned);
        }

        private void SetPrivate(string field, object value)
        {
            typeof(MovementSettings)
                .GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(_settings, value);
        }
    }
}
