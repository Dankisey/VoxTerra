using _Project.Code.Client.Presentation.Characters;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    /// <summary>
    /// Вторичное движение: мах кистями, качание и наклон корпуса, присед при приземлении.
    /// </summary>
    /// <remarks>
    /// Проверяется без сцены: класс знает только числа. Смысл этих тестов не в красоте —
    /// её видно глазами, — а в том, что движение вообще привязано к тому, к чему должно:
    /// мах к скорости, наклон к ускорению, присед к скорости падения. Развязанная связь
    /// выглядит как «анимация живёт своей жизнью», и объяснение этому обычно ищут в числах,
    /// а не в коде.
    /// </remarks>
    [TestFixture]
    public sealed class BodyMotionTests
    {
        private const float FRAME = 1f / 60f;
        private const float SCALE = 1f;
        private const float RUN_SPEED = 6f;

        private CharacterAnimationSettings _settings;
        private BodyMotion _body;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<CharacterAnimationSettings>();
            _body = new BodyMotion();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void Standing_KeepsHandsBesideTheBody()
        {
            Step(float3.zero, float3.zero, 0f, false);

            Assert.AreEqual(-_settings.HandSideOffset, _body.LeftHand.x, 0.0001f);
            Assert.AreEqual(_settings.HandSideOffset, _body.RightHand.x, 0.0001f);
            Assert.AreEqual(_settings.HandHeight, _body.LeftHand.y, 0.0001f);
        }

        /// <remarks>
        /// Кисти ходят в противофазе ногам и друг другу: в любой момент одна впереди, другая
        /// позади. Одинаковый мах обеими руками читается как марш, а не как бег.
        /// </remarks>
        [Test]
        public void Running_SwingsHandsInOppositePhase()
        {
            float3 velocity = new float3(0f, 0f, RUN_SPEED);
            bool sawOppositeSigns = false;

            for (int frame = 1; frame <= 60; frame++)
            {
                float phase = frame * FRAME / 0.625f % 1f;

                Step(velocity, PositionAt(frame), phase, false);

                float3 localLeft = _body.LeftHand - PositionAt(frame);
                float3 localRight = _body.RightHand - PositionAt(frame);

                if (math.abs(localLeft.z) > 0.02f && localLeft.z * localRight.z < 0f)
                    sawOppositeSigns = true;
            }

            Assert.IsTrue(sawOppositeSigns, "кисти ни разу не разошлись по фазе");
        }

        /// <remarks>
        /// Размах растёт со скоростью: на месте руки висят, на бегу машут. Иначе персонаж,
        /// стоящий смирно, дёргает руками.
        /// </remarks>
        [Test]
        public void HandSwing_GrowsWithSpeed()
        {
            float standing = SwingRangeAt(0f);
            float walking = SwingRangeAt(2f);
            float running = SwingRangeAt(RUN_SPEED);

            Assert.Less(standing, 0.01f, "на месте руки машут");
            Assert.Greater(walking, standing);
            Assert.Greater(running, walking);
        }

        /// <remarks>
        /// Наклон идёт от ускорения, а не от скорости: на ровном бегу тело стоит прямо,
        /// а кренится в момент разгона и торможения. Это то, что читается как масса.
        /// </remarks>
        [Test]
        public void Acceleration_LeansTheBodyForward()
        {
            for (int frame = 1; frame <= 20; frame++)
                Step(new float3(0f, 0f, frame * 0.4f), PositionAt(frame), 0f, false);

            Assert.Greater(_body.Lean, 0f, "разгон не наклонил корпус вперёд");

            for (int frame = 21; frame <= 60; frame++)
                Step(new float3(0f, 0f, math.max(0f, 8f - (frame - 20) * 0.4f)), PositionAt(frame), 0f, false);

            Assert.Less(_body.Lean, 0f, "торможение не откинуло корпус назад");
        }

        [Test]
        public void SteadySpeed_KeepsTheBodyUpright()
        {
            for (int frame = 1; frame <= 120; frame++)
                Step(new float3(0f, 0f, RUN_SPEED), PositionAt(frame), 0f, false);

            Assert.AreEqual(0f, math.degrees(_body.Lean), 0.5f);
        }

        /// <remarks>
        /// Присед заводится в момент касания земли и глубиной отвечает скорости падения:
        /// спрыгнул с уступа — мягко, свалился с горы — глубоко.
        /// </remarks>
        [Test]
        public void Landing_CrouchesByFallSpeed()
        {
            float3 falling = new float3(0f, -10f, 0f);

            for (int frame = 1; frame <= 10; frame++)
                Step(falling, float3.zero, 0f, true);

            Step(float3.zero, float3.zero, 0f, false);

            float crouch = _body.HipDrop;

            Assert.Greater(crouch, 0.05f, "приземление не дало приседа");
            Assert.LessOrEqual(crouch, _settings.MaxLandingCrouch + 0.0001f, "присед глубже предела");

            for (int frame = 1; frame <= 60; frame++)
                Step(float3.zero, float3.zero, 0f, false);

            Assert.Less(_body.HipDrop, 0.001f, "присед не распрямился");
        }

        [Test]
        public void SoftLanding_CrouchesLessThanHardOne()
        {
            float soft = CrouchAfterFall(-3f);

            _body = new BodyMotion();

            float hard = CrouchAfterFall(-20f);

            Assert.Less(soft, hard);
        }

        /// <remarks>
        /// Голова добирает то, что корпус не довернул: он останавливается в мёртвой зоне,
        /// и без головы персонаж выглядит косящим мимо собственного прицела.
        /// </remarks>
        [Test]
        public void Head_TurnsTowardsLook()
        {
            float headYaw = HeadYawAfterLooking(math.radians(40f), 0f, 120);

            Assert.AreEqual(40f, math.degrees(headYaw), 1f);
        }

        [Test]
        public void Head_LookingStraightAhead_StaysStraight()
        {
            float headYaw = HeadYawAfterLooking(math.radians(70f), math.radians(70f), 120);

            Assert.AreEqual(0f, math.degrees(headYaw), 0.5f);
        }

        /// <remarks>
        /// Без предела голова уходила бы за спину: после большого разворота корпус
        /// останавливается, не догнав взгляд.
        /// </remarks>
        [Test]
        public void Head_DoesNotTurnBeyondTheLimit()
        {
            float headYaw = HeadYawAfterLooking(math.radians(170f), 0f, 240);

            Assert.AreEqual(_settings.MaxHeadYawDegrees, math.degrees(headYaw), 1f);
        }

        /// <remarks>
        /// Курс корпуса приходит кватернионом, то есть свёрнутым, а угол взгляда копится
        /// клиентом без свёртки. Несвёрнутая разница вывернула бы голову на оборот: взгляд
        /// на 190° — это 170° влево, а не 190° вправо.
        /// </remarks>
        [Test]
        public void Head_LookBeyondHalfTurn_GoesTheShortWay()
        {
            float headYaw = HeadYawAfterLooking(math.radians(190f), 0f, 240);

            Assert.Less(headYaw, 0f, "голова пошла длинной дугой");
            Assert.AreEqual(-_settings.MaxHeadYawDegrees, math.degrees(headYaw), 1f);
        }

        /// <remarks>
        /// Сглаживание — не украшение: зрителю угол взгляда приезжает ступеньками,
        /// и голова без сглаживания дёргалась бы на каждой посылке.
        /// </remarks>
        [Test]
        public void Head_DoesNotSnapToLookInOneFrame()
        {
            float afterOneFrame = HeadYawAfterLooking(math.radians(60f), 0f, 1);

            Assert.Greater(afterOneFrame, 0f, "голова не тронулась вовсе");
            Assert.Less(math.degrees(afterOneFrame), 30f, "голова прыгнула к взгляду за кадр");
        }

        /// <remarks>
        /// Питч едет по сети ради стрелкового оружия: направление выстрела задаётся им,
        /// и проверять попадание обязан сервер. Голова — первое, что этот угол показывает.
        /// </remarks>
        [Test]
        public void Head_FollowsLookPitch()
        {
            float headPitch = HeadPitchAfterLooking(math.radians(30f), 120);

            Assert.AreEqual(30f, math.degrees(headPitch), 1f);
        }

        /// <remarks>
        /// Камере разрешено уходить до 80° вниз — она облетает персонажа сверху, — а шея
        /// так не гнётся. Голова просто перестаёт следовать за камерой в крайних положениях.
        /// </remarks>
        [Test]
        public void Head_DoesNotPitchBeyondTheLimit()
        {
            float down = HeadPitchAfterLooking(math.radians(80f), 240);
            float up = HeadPitchAfterLooking(math.radians(-75f), 240);

            Assert.AreEqual(_settings.MaxHeadPitchDegrees, math.degrees(down), 1f);
            Assert.AreEqual(-_settings.MaxHeadPitchDegrees, math.degrees(up), 1f);
        }

        private float CrouchAfterFall(float verticalSpeed)
        {
            for (int frame = 1; frame <= 10; frame++)
                Step(new float3(0f, verticalSpeed, 0f), float3.zero, 0f, true);

            Step(float3.zero, float3.zero, 0f, false);

            return _body.HipDrop;
        }

        /// <summary>Разброс кисти по продольной оси за цикл походки на заданной скорости.</summary>
        private float SwingRangeAt(float speed)
        {
            BodyMotion motion = new BodyMotion();
            float3 velocity = new float3(0f, 0f, speed);
            float lowest = float.MaxValue;
            float highest = float.MinValue;

            for (int frame = 1; frame <= 60; frame++)
            {
                float phase = frame * FRAME / 0.625f % 1f;

                motion.Update(float3.zero, quaternion.identity, float2.zero, velocity, phase, false, SCALE, FRAME, _settings);

                lowest = math.min(lowest, motion.LeftHand.z);
                highest = math.max(highest, motion.LeftHand.z);
            }

            return highest - lowest;
        }

        private static float3 PositionAt(int frame)
        {
            return new float3(0f, 0f, frame * FRAME * RUN_SPEED);
        }

        private void Step(float3 velocity, float3 root, float gaitPhase, bool isAirborne)
        {
            _body.Update(root, quaternion.identity, float2.zero, velocity, gaitPhase, isAirborne, SCALE, FRAME, _settings);
        }

        /// <summary>Гоняет кадры на месте с заданным взглядом и отдаёт доворот головы.</summary>
        private float HeadYawAfterLooking(float lookYaw, float bodyYaw, int frames)
        {
            LookFor(new float2(lookYaw, 0f), bodyYaw, frames);

            return _body.HeadYaw;
        }

        /// <summary>Тот же прогон, но отдаёт наклон головы.</summary>
        private float HeadPitchAfterLooking(float lookPitch, int frames)
        {
            LookFor(new float2(0f, lookPitch), 0f, frames);

            return _body.HeadPitch;
        }

        private void LookFor(float2 look, float bodyYaw, int frames)
        {
            quaternion rotation = quaternion.RotateY(bodyYaw);

            for (int frame = 1; frame <= frames; frame++)
                _body.Update(float3.zero, rotation, look, float3.zero, 0f, false, SCALE, FRAME, _settings);
        }
    }
}
