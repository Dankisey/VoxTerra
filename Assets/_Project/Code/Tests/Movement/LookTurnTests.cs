using _Project.Code.Shared.Gameplay.Features.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Movement
{
    /// <summary>
    /// Разворот корпуса по углу взгляда: мёртвая зона, предел за тик, отсутствие проскока.
    /// </summary>
    /// <remarks>
    /// Функция без состояния и без мира, поэтому проверяется напрямую, без сцены и сущностей.
    /// Проверять её стоит именно тестом: и слишком маленькая мёртвая зона, и слишком большой
    /// предел за тик дают не ошибку, а неприятное управление, которое потом объясняют
    /// «так ощущается».
    /// </remarks>
    [TestFixture]
    public sealed class LookTurnTests
    {
        private const float DEAD_ZONE_DEGREES = 45f;
        private const float MAX_TURN_DEGREES = 12f;
        private const float TOLERANCE_DEGREES = 0.01f;

        private MovementSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<MovementSettings>();

            SetFloat("_turnDeadZoneDegrees", DEAD_ZONE_DEGREES);
            SetFloat("_maxTurnDegreesPerTick", MAX_TURN_DEGREES);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void LookInsideDeadZone_KeepsRotation()
        {
            quaternion rotation = quaternion.identity;
            float lookYaw = math.radians(DEAD_ZONE_DEGREES - 1f);

            quaternion turned = MovementStep.TurnedTowardsLook(rotation, lookYaw, _settings);

            Assert.AreEqual(0f, YawDegreesOf(turned), TOLERANCE_DEGREES);
        }

        /// <remarks>
        /// Проверяются точки по обе стороны от границы, а не сама граница: ровно на ней
        /// исход решает округление float, и тест на это утверждал бы точность, а не замысел.
        /// </remarks>
        [Test]
        public void DeadZoneEdge_SeparatesStandingFromTurning()
        {
            const float MARGIN_DEGREES = 0.1f;

            quaternion inside = MovementStep.TurnedTowardsLook(
                quaternion.identity,
                math.radians(DEAD_ZONE_DEGREES - MARGIN_DEGREES),
                _settings);

            quaternion outside = MovementStep.TurnedTowardsLook(
                quaternion.identity,
                math.radians(DEAD_ZONE_DEGREES + MARGIN_DEGREES),
                _settings);

            Assert.AreEqual(0f, YawDegreesOf(inside), TOLERANCE_DEGREES, "внутри мёртвой зоны корпус стоит");
            Assert.AreEqual(MAX_TURN_DEGREES, YawDegreesOf(outside), TOLERANCE_DEGREES, "за мёртвой зоной корпус идёт");
        }

        [Test]
        public void LookOutsideDeadZone_TurnsByLimit()
        {
            quaternion turned = MovementStep.TurnedTowardsLook(
                quaternion.identity,
                math.radians(90f),
                _settings);

            Assert.AreEqual(MAX_TURN_DEGREES, YawDegreesOf(turned), TOLERANCE_DEGREES);
        }

        /// <remarks>
        /// Тот самый случай из плана: рывок мыши на разворот кругом. Пройти надо 180 минус
        /// мёртвая зона, то есть 135 градусов по 12 за тик — двенадцать тиков, последний
        /// неполный.
        /// </remarks>
        [Test]
        public void HalfTurnFlick_SettlesInPredictableTickCount()
        {
            quaternion rotation = quaternion.identity;
            float lookYaw = math.radians(180f);
            int expectedTicks = (int)math.ceil((180f - DEAD_ZONE_DEGREES) / MAX_TURN_DEGREES);

            for (int tick = 0; tick < expectedTicks; tick++)
            {
                quaternion next = MovementStep.TurnedTowardsLook(rotation, lookYaw, _settings);
                float step = math.abs(YawDegreesOf(next) - YawDegreesOf(rotation));

                Assert.LessOrEqual(step, MAX_TURN_DEGREES + TOLERANCE_DEGREES, "тик " + tick);

                rotation = next;
            }

            float difference = math.abs(math.degrees(MovementStep.WrappedAngle(lookYaw - MovementStep.YawOf(rotation))));

            Assert.LessOrEqual(difference, DEAD_ZONE_DEGREES + TOLERANCE_DEGREES);
        }

        [Test]
        public void Turning_NeverOvershootsTheLook()
        {
            quaternion rotation = quaternion.identity;
            float lookYaw = math.radians(50f);
            float sign = math.sign(MovementStep.WrappedAngle(lookYaw - MovementStep.YawOf(rotation)));

            for (int tick = 0; tick < 100; tick++)
            {
                rotation = MovementStep.TurnedTowardsLook(rotation, lookYaw, _settings);

                float difference = MovementStep.WrappedAngle(lookYaw - MovementStep.YawOf(rotation));

                if (math.abs(difference) <= math.radians(TOLERANCE_DEGREES))
                    continue;

                Assert.AreEqual(sign, math.sign(difference), "тик " + tick + ": корпус проскочил взгляд");
            }
        }

        /// <remarks>
        /// Разворот идёт короткой дугой: взгляд на 190 градусов — это 170 градусов влево,
        /// а не 190 вправо.
        /// </remarks>
        [Test]
        public void Turning_TakesTheShorterArc()
        {
            quaternion turned = MovementStep.TurnedTowardsLook(
                quaternion.identity,
                math.radians(190f),
                _settings);

            Assert.AreEqual(-MAX_TURN_DEGREES, YawDegreesOf(turned), TOLERANCE_DEGREES);
        }

        [Test]
        public void WrappedAngle_MapsToHalfTurnRange()
        {
            Assert.AreEqual(-170f, math.degrees(MovementStep.WrappedAngle(math.radians(190f))), TOLERANCE_DEGREES);
            Assert.AreEqual(170f, math.degrees(MovementStep.WrappedAngle(math.radians(-190f))), TOLERANCE_DEGREES);
            Assert.AreEqual(0f, math.degrees(MovementStep.WrappedAngle(math.radians(720f))), TOLERANCE_DEGREES);
        }

        /// <remarks>
        /// Наклоны корпуса — дело отображения, в симуляции у персонажа только курс. Поворот
        /// с питчем на входе обязан вернуться чистым поворотом вокруг Y.
        /// </remarks>
        [Test]
        public void Turning_DropsPitchAndRoll()
        {
            quaternion tilted = quaternion.Euler(math.radians(30f), 0f, math.radians(20f));

            quaternion turned = MovementStep.TurnedTowardsLook(tilted, math.radians(180f), _settings);
            float3 up = math.mul(turned, math.up());

            Assert.AreEqual(1f, up.y, 0.001f);
        }

        private static float YawDegreesOf(quaternion rotation)
        {
            return math.degrees(MovementStep.YawOf(rotation));
        }

        private void SetFloat(string field, float value)
        {
            typeof(MovementSettings)
                .GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(_settings, value);
        }
    }
}
