using _Project.Code.Shared.Gameplay.Features.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class LookTurnTests
    {
        private const float DEAD_ZONE_DEGREES = 45f;
        private const float MAX_TURN_DEGREES = 12f;
        private const float CATCH_UP_SHARE = 0.25f;
        private const float TOLERANCE_DEGREES = 0.01f;

        private MovementSettings _settings;
        private readonly MovementStep _movementStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public LookTurnTests()
        {
            _movementStep = _testComposition.Get<MovementStep>();
        }

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<MovementSettings>();

            SetPrivate(MovementSettings.STANDING_TURN_DEAD_ZONE_DEGREES_FIELD, DEAD_ZONE_DEGREES);
            SetPrivate(MovementSettings.STANDING_MAX_TURN_DEGREES_PER_TICK_FIELD, MAX_TURN_DEGREES);
            SetPrivate(MovementSettings.STANDING_TURN_CATCH_UP_SHARE_FIELD, CATCH_UP_SHARE);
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

        [Test]
        public void DeadZoneEdge_SeparatesStandingFromTurning()
        {
            const float MARGIN_DEGREES = 0.1f;

            Assert.AreEqual(0f, TurnWhileStanding(0f, DEAD_ZONE_DEGREES - MARGIN_DEGREES), TOLERANCE_DEGREES, "Body stays still inside the zone");
            Assert.AreEqual(MAX_TURN_DEGREES, TurnWhileStanding(0f, DEAD_ZONE_DEGREES + MARGIN_DEGREES), TOLERANCE_DEGREES, "Body turns outside the zone");
        }

        [Test]
        public void LookOutsideDeadZone_TurnsByLimit()
        {
            Assert.AreEqual(MAX_TURN_DEGREES, TurnWhileStanding(0f, 90f), TOLERANCE_DEGREES);
            Assert.AreEqual(-MAX_TURN_DEGREES, TurnWhileStanding(0f, -90f), TOLERANCE_DEGREES);
        }

        [Test]
        public void FlickBeyondHalfTurn_KeepsTheDirectionOfTheFlick()
        {
            Assert.Less(TurnWhileStanding(0f, -200f), 0f, "Left flick turns the body left");
            Assert.Greater(TurnWhileStanding(0f, 200f), 0f, "Right flick turns the body right");
        }

        [Test]
        public void FullTurnFlick_MovesTheBody()
        {
            Assert.Less(TurnWhileStanding(0f, -370f), 0f);
        }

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

        [Test]
        public void HalfTurnFlick_SettlesInPredictableTickCount()
        {
            const float LOOK_DEGREES = 180f;

            float bodyDegrees = 0f;
            int expectedTicks = (int)math.ceil((LOOK_DEGREES - DEAD_ZONE_DEGREES) / MAX_TURN_DEGREES);

            for (int tick = 0; tick < expectedTicks; tick++)
            {
                float next = TurnWhileStanding(bodyDegrees, LOOK_DEGREES);

                Assert.LessOrEqual(math.abs(next - bodyDegrees), MAX_TURN_DEGREES + TOLERANCE_DEGREES, "tick " + tick);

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

                Assert.LessOrEqual(bodyDegrees, LOOK_DEGREES + TOLERANCE_DEGREES, "tick " + tick + ": body turned past look yaw");
            }
        }

        [Test]
        public void YawOf_ReadsTheCourseBack()
        {
            const float COURSE_DEGREES = 123f;

            quaternion rotation = quaternion.RotateY(math.radians(COURSE_DEGREES));

            Assert.AreEqual(COURSE_DEGREES, math.degrees(_movementStep.YawOf(rotation)), TOLERANCE_DEGREES);
        }

        [Test]
        public void Moving_SnapsTheBodyToTheLook()
        {
            Assert.AreEqual(30f, TurnWhileMoving(0f, 30f), TOLERANCE_DEGREES);
            Assert.AreEqual(-DEAD_ZONE_DEGREES + 1f, TurnWhileMoving(0f, -DEAD_ZONE_DEGREES + 1f), TOLERANCE_DEGREES);
            Assert.AreEqual(400f, TurnWhileMoving(0f, 400f), TOLERANCE_DEGREES, "Unwrapped look angle must be followed in full");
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
            float turned = _movementStep.TurnedTowardsLook(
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
