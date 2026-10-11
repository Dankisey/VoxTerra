using _Project.Code.Shared.Gameplay.Features.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Movement
{
    /// <remarks>Углы нигде не свёрнуты в один оборот: свёртка разворачивает корпус не в ту сторону при рывке больше полуоборота.</remarks>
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
            float turned = TurnWhileStanding(0f, DEAD_ZONE_DEGREES - 1f);

            Assert.AreEqual(0f, turned, TOLERANCE_DEGREES);
        }

        /// <remarks>Проверяются точки по обе стороны от границы: ровно на ней исход решает округление float.</remarks>
        [Test]
        public void DeadZoneEdge_SeparatesStandingFromTurning()
        {
            const float MARGIN_DEGREES = 0.1f;

            Assert.AreEqual(0f, TurnWhileStanding(0f, DEAD_ZONE_DEGREES - MARGIN_DEGREES), TOLERANCE_DEGREES, "внутри зоны корпус стоит");
            Assert.AreEqual(MAX_TURN_DEGREES, TurnWhileStanding(0f, DEAD_ZONE_DEGREES + MARGIN_DEGREES), TOLERANCE_DEGREES, "за зоной корпус идёт");
        }

        [Test]
        public void LookOutsideDeadZone_TurnsByLimit()
        {
            Assert.AreEqual(MAX_TURN_DEGREES, TurnWhileStanding(0f, 90f), TOLERANCE_DEGREES);
            Assert.AreEqual(-MAX_TURN_DEGREES, TurnWhileStanding(0f, -90f), TOLERANCE_DEGREES);
        }

        /// <remarks>Свёрнутая разница рывка влево дала бы короткую дугу и увела корпус вправо, против мыши.</remarks>
        [Test]
        public void FlickBeyondHalfTurn_KeepsTheDirectionOfTheFlick()
        {
            Assert.Less(TurnWhileStanding(0f, -200f), 0f, "рывок влево — корпус влево");
            Assert.Greater(TurnWhileStanding(0f, 200f), 0f, "рывок вправо — корпус вправо");
        }

        /// <remarks>Свёртка сделала бы из рывка больше оборота влево малый поворот вправо — внутри мёртвой зоны, и корпус не тронулся бы.</remarks>
        [Test]
        public void FullTurnFlick_MovesTheBody()
        {
            Assert.Less(TurnWhileStanding(0f, -370f), 0f);
        }

        /// <remarks>Без догона рывок на несколько оборотов шёл бы секундами по предельному повороту за тик.</remarks>
        [Test]
        public void FlickBeyondHalfTurn_TurnsByTheCatchUpShare()
        {
            const float LOOK_DEGREES = 360f;

            Assert.AreEqual(LOOK_DEGREES * CATCH_UP_SHARE, TurnWhileStanding(0f, LOOK_DEGREES), TOLERANCE_DEGREES);
        }

        [Test]
        public void ThreeTurnFlick_SettlesWithinASecond()
        {
            const float LOOK_DEGREES = 3f * 360f;
            const int TICKS_IN_SECOND = 30;

            float bodyDegrees = 0f;

            for (int tick = 0; tick < TICKS_IN_SECOND; tick++)
                bodyDegrees = TurnWhileStanding(bodyDegrees, LOOK_DEGREES);

            Assert.LessOrEqual(LOOK_DEGREES - bodyDegrees, DEAD_ZONE_DEGREES + TOLERANCE_DEGREES);
        }

        [Test]
        public void FlickWithinHalfTurn_TurnsAtTheSteadyLimit()
        {
            Assert.AreEqual(MAX_TURN_DEGREES, TurnWhileStanding(0f, 179f), TOLERANCE_DEGREES);
        }

        /// <remarks>Пройти надо пол-оборота минус мёртвая зона по предельному повороту за тик; последний тик неполный.</remarks>
        [Test]
        public void HalfTurnFlick_SettlesInPredictableTickCount()
        {
            const float LOOK_DEGREES = 180f;

            float bodyDegrees = 0f;
            int expectedTicks = (int)math.ceil((LOOK_DEGREES - DEAD_ZONE_DEGREES) / MAX_TURN_DEGREES);

            for (int tick = 0; tick < expectedTicks; tick++)
            {
                float next = TurnWhileStanding(bodyDegrees, LOOK_DEGREES);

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
                bodyDegrees = TurnWhileStanding(bodyDegrees, LOOK_DEGREES);

                Assert.LessOrEqual(bodyDegrees, LOOK_DEGREES + TOLERANCE_DEGREES, "тик " + tick + ": корпус проскочил взгляд");
            }
        }

        /// <remarks>Мост поднимает курс появившегося персонажа из кватерниона поворота.</remarks>
        [Test]
        public void YawOf_ReadsTheCourseBack()
        {
            const float COURSE_DEGREES = 123f;

            quaternion rotation = quaternion.RotateY(math.radians(COURSE_DEGREES));

            Assert.AreEqual(COURSE_DEGREES, math.degrees(MovementStep.YawOf(rotation)), TOLERANCE_DEGREES);
        }

        [Test]
        public void Moving_SnapsTheBodyToTheLook()
        {
            Assert.AreEqual(30f, TurnWhileMoving(0f, 30f), TOLERANCE_DEGREES);
            Assert.AreEqual(-DEAD_ZONE_DEGREES + 1f, TurnWhileMoving(0f, -DEAD_ZONE_DEGREES + 1f), TOLERANCE_DEGREES);
            Assert.AreEqual(400f, TurnWhileMoving(0f, 400f), TOLERANCE_DEGREES, "несвёрнутый угол взгляда обязан дойти целиком");
        }

        private float TurnWhileStanding(float bodyDegrees, float lookDegrees)
        {
            return TurnedBy(bodyDegrees, lookDegrees, false);
        }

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
