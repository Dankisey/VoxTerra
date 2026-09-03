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
        private const float ANKLE_HEIGHT = 0.125f;
        private const float HIP_HEIGHT = 0.5f;
        private const float SHOULDER_HEIGHT = 1.125f;
        private const float SHOULDER_HALF_WIDTH = 0.15625f;
        private const float ARM_REST_LENGTH = 0.5f;

        private CharacterAnimationSettings _settings;
        private CharacterProportions _proportions;
        private BodyMotion _body;

        [SetUp]
        public void SetUp()
        {
            _settings = CharacterAnimationSettings.CreateDefault();
            _body = new BodyMotion();
            _proportions = CharacterProportions.From(
                SCALE,
                ANKLE_HEIGHT,
                HIP_HEIGHT,
                SHOULDER_HEIGHT,
                SHOULDER_HALF_WIDTH,
                ARM_REST_LENGTH,
                _settings);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        /// <remarks>
        /// Жалоба с приёмки: кисти заходят внутрь тела. Зазор до средней линии — правило,
        /// а не число для подстройки, и держаться он обязан в покое так же, как на бегу.
        /// Кисть при этом висит ниже плеча и выше таза: рука — маятник на плечевом суставе,
        /// а не точка, подвешенная к ступням на фиксированной высоте.
        /// </remarks>
        [Test]
        public void Standing_KeepsHandsBesideTheBody()
        {
            Step(float3.zero, float3.zero, 0f, false);

            Assert.AreEqual(-_settings.Arms.HandClearance, _body.LeftHand.x, 0.001f);
            Assert.AreEqual(_settings.Arms.HandClearance, _body.RightHand.x, 0.001f);
            Assert.Less(_body.LeftHand.y, SHOULDER_HEIGHT, "кисть оказалась выше плеча");
            Assert.Greater(_body.LeftHand.y, HIP_HEIGHT, "кисть оказалась ниже таза");
        }

        /// <remarks>
        /// Кисти не имеют права зайти в торс ни в какой фазе маха. Прежний мах ездил прямым
        /// отрезком на постоянном отступе 0.3, оставляя до бока торса два миллиметра: части
        /// сливались на экране, а на крене корпуса пересекались.
        /// </remarks>
        [Test]
        public void Running_NeverPullsHandsIntoTheTorso()
        {
            float3 velocity = new float3(0f, 0f, RUN_SPEED);

            for (int frame = 1; frame <= 120; frame++)
            {
                float phase = frame * FRAME / 0.3f % 1f;

                Step(velocity, PositionAt(frame), phase, false);

                float3 localLeft = _body.LeftHand - PositionAt(frame);
                float3 localRight = _body.RightHand - PositionAt(frame);

                Assert.LessOrEqual(localLeft.x, -_settings.Arms.HandClearance + 0.001f, "левая, кадр " + frame);
                Assert.GreaterOrEqual(localRight.x, _settings.Arms.HandClearance - 0.001f, "правая, кадр " + frame);
            }
        }

        /// <remarks>
        /// Мах идёт по дуге вокруг плеча, значит вынесенная вперёд кисть обязана быть выше
        /// висящей. Прежний мах ездил прямым отрезком на постоянной высоте — и рука читалась
        /// как камушек на верёвочке, а не как рука.
        /// </remarks>
        [Test]
        public void HandSwing_RaisesTheHandAtTheEndsOfTheArc()
        {
            float3 velocity = new float3(0f, 0f, RUN_SPEED);
            float lowestAtRest = float.MaxValue;
            float highestAtSwing = float.MinValue;

            // Первые полсекунды пропускаются: наклон корпуса на разгоне ещё нарастает,
            // а он тоже двигает кисть по вертикали. Сравнивать высоту кисти можно только
            // при установившемся наклоне, иначе тест меряет не дугу маха, а разгон.
            const int SETTLE_FRAMES = 30;

            for (int frame = SETTLE_FRAMES; frame <= 150; frame++)
            {
                float phase = frame * FRAME / 0.3f % 1f;

                Step(velocity, float3.zero, phase, false);

                if (math.abs(_body.LeftHand.z) < 0.02f)
                    lowestAtRest = math.min(lowestAtRest, _body.LeftHand.y);

                if (math.abs(_body.LeftHand.z) > 0.1f)
                    highestAtSwing = math.max(highestAtSwing, _body.LeftHand.y);
            }

            Assert.Greater(highestAtSwing, lowestAtRest + 0.01f, "кисть на махе не поднялась — дуги нет");
        }

        /// <remarks>
        /// Жалоба с приёмки: при движении <b>вбок</b> кисти залетают внутрь тела. Зажим
        /// по зазору стоял в осях тела и отрабатывал честно, но сглаживание шло уже
        /// в мировых координатах — а экспоненциальный догон движущейся цели даёт постоянное
        /// отставание. При боковом беге 6 м/с с постоянной 0.05 с это около трети метра
        /// ровно вдоль той оси, которую зажим и охраняет. Теперь сглаживается смещение
        /// в осях тела, и переносу отставать не в чем.
        /// </remarks>
        [Test]
        public void Strafing_KeepsHandsOutsideTheTorso()
        {
            float3 velocity = new float3(RUN_SPEED, 0f, 0f);

            for (int frame = 1; frame <= 180; frame++)
            {
                float phase = frame * FRAME / 0.3f % 1f;
                float3 root = new float3(frame * FRAME * RUN_SPEED, 0f, 0f);

                Step(velocity, root, phase, false);

                float3 localLeft = _body.LeftHand - root;
                float3 localRight = _body.RightHand - root;

                Assert.LessOrEqual(localLeft.x, -_settings.Arms.HandClearance + 0.001f, "левая, кадр " + frame);
                Assert.GreaterOrEqual(localRight.x, _settings.Arms.HandClearance - 0.001f, "правая, кадр " + frame);
            }
        }

        /// <remarks>
        /// Кисти ходят в противофазе ногам и друг другу: в любой момент одна впереди другой.
        /// Одинаковый мах обеими руками читается как марш, а не как движение.
        ///
        /// Сравниваются кисти между собой, а не каждая с нулём. Ноль — это ступни, а кисти
        /// в движении обе вынесены вперёд: их несёт и наклон корпуса, и сама беговая поза.
        /// Проверка «одна впереди нуля, другая позади» держалась только на том, что вынос
        /// был больше наклона, и красилась красным от любой подстройки чисел.
        /// </remarks>
        [Test]
        public void Running_SwingsHandsInOppositePhase()
        {
            const float MEANINGFUL_SEPARATION = 0.05f;

            float3 velocity = new float3(0f, 0f, RUN_SPEED);
            bool sawLeftAhead = false;
            bool sawRightAhead = false;

            for (int frame = 1; frame <= 60; frame++)
            {
                float phase = frame * FRAME / 0.625f % 1f;

                Step(velocity, PositionAt(frame), phase, false);

                float separation = _body.LeftHand.z - _body.RightHand.z;

                sawLeftAhead |= separation > MEANINGFUL_SEPARATION;
                sawRightAhead |= separation < -MEANINGFUL_SEPARATION;
            }

            Assert.IsTrue(sawLeftAhead, "левая кисть ни разу не ушла вперёд правой");
            Assert.IsTrue(sawRightAhead, "правая кисть ни разу не ушла вперёд левой");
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

        /// <remarks>
        /// Изменение против прежнего поведения, и сознательное. Раньше на ровном бегу корпус
        /// стоял строго прямо: наклон шёл только от ускорения, а ускорение в этой игре
        /// мгновенное — скорость выставляется за тик, всплеск живёт один кадр. Снаружи это
        /// и было той жалобой, что «импакта нет»: тело просто едет, не упираясь.
        /// </remarks>
        [Test]
        public void SteadySpeed_LeansTheBodyForward()
        {
            for (int frame = 1; frame <= 120; frame++)
                Step(new float3(0f, 0f, RUN_SPEED), PositionAt(frame), 0f, false);

            Assert.AreEqual(_settings.Body.RunLeanDegrees, math.degrees(_body.Lean), 0.5f);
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
            Assert.LessOrEqual(crouch, _settings.Body.MaxCrouch + 0.0001f, "присед глубже предела");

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

        [Test]
        public void AnimationHipsBelowLimit_AreRaisedToMaximumCrouch()
        {
            float3 rest = new float3(0f, HIP_HEIGHT, 0f);
            float3 sampled = new float3(0f, -0.2f, 0f);

            float3 limited = BodyMotion.LimitedAnimationHipsPosition(sampled, rest, _settings.Body.MaxCrouch);

            Assert.AreEqual(HIP_HEIGHT - _settings.Body.MaxCrouch, limited.y, 0.0001f);
        }

        [Test]
        public void AnimationHipsWithinLimit_RemainUntouched()
        {
            float3 rest = new float3(0f, HIP_HEIGHT, 0f);

            // Высота берётся от позы покоя, а не числом: предел приседа отсчитывается от неё,
            // и абсолютное число разъезжалось с арматурой при каждой правке пропорций.
            float3 sampled = new float3(0.03f, HIP_HEIGHT - _settings.Body.MaxCrouch * 0.5f, -0.07f);

            float3 limited = BodyMotion.LimitedAnimationHipsPosition(sampled, rest, _settings.Body.MaxCrouch);

            Assert.AreEqual(sampled, limited);
        }

        [Test]
        public void AnimationCrouchLimit_PreservesHorizontalMotion()
        {
            float3 rest = new float3(0f, HIP_HEIGHT, 0f);
            float3 sampled = new float3(0.18f, -0.2f, -0.11f);

            float3 limited = BodyMotion.LimitedAnimationHipsPosition(sampled, rest, _settings.Body.MaxCrouch);

            Assert.AreEqual(sampled.x, limited.x);
            Assert.AreEqual(sampled.z, limited.z);
        }

        [Test]
        public void Head_FreeCameraDoesNotTurnTheHead()
        {
            float headYaw = HeadYawAfterLooking(math.radians(40f), 0f, false, 120);

            Assert.AreEqual(0f, math.degrees(headYaw), 0.0001f);
        }

        [Test]
        public void Head_FreeCameraDoesNotPitchTheHead()
        {
            float headPitch = HeadPitchAfterLooking(math.radians(30f), false, 120);

            Assert.AreEqual(0f, math.degrees(headPitch), 0.0001f);
        }

        [Test]
        public void Head_CombatCameraTurnsYawRelativeToTheBody()
        {
            float headYaw = HeadYawAfterLooking(math.radians(40f), math.radians(10f), true, 120);

            Assert.AreEqual(30f, math.degrees(headYaw), 0.1f);
        }

        [Test]
        public void Head_CombatCameraTurnsPitch()
        {
            float headPitch = HeadPitchAfterLooking(math.radians(30f), true, 120);

            Assert.AreEqual(30f, math.degrees(headPitch), 0.1f);
        }

        [Test]
        public void DodgePose_LeansAndPullsHandsOppositeToTheDirection()
        {
            for (int frame = 1; frame <= 12; frame++)
            {
                _body.Update(
                    float3.zero,
                    quaternion.identity,
                    float2.zero,
                    false,
                    true,
                    0f,
                    float3.zero,
                    0f,
                    false,
                    _proportions,
                    FRAME,
                    _settings);
            }

            Assert.That(_body.Lean, Is.GreaterThan(0f));
            Assert.That(_body.LeftHand.z, Is.LessThan(-0.01f));
            Assert.That(_body.RightHand.z, Is.LessThan(-0.01f));
        }

        [Test]
        public void DodgePose_TrailsFeetWithoutChangingTheirHeight()
        {
            float3 foot = new float3(0.2f, 0.1f, 0.6f);

            float3 trailed = DodgePose.TrailingFoot(foot, 0f, 1f, 0.2f);

            Assert.That(trailed.x, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(trailed.y, Is.EqualTo(0.1f).Within(0.0001f));
            Assert.That(trailed.z, Is.EqualTo(0.4f).Within(0.0001f));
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

                motion.Update(float3.zero, quaternion.identity, float2.zero, false, velocity, phase, false, _proportions, FRAME, _settings);

                lowest = math.min(lowest, motion.LeftHand.z);
                highest = math.max(highest, motion.LeftHand.z);
            }

            return highest - lowest;
        }

        private static float3 PositionAt(int frame)
        {
            return new float3(0f, 0f, frame * FRAME * RUN_SPEED);
        }

        /// <remarks>
        /// Жалоба глазами: серия прыжков с зажатой клавишей выглядит странно. Все отрывы были
        /// одинаковыми — качание корпуса идёт от фазы походки, а она к моменту касания земли
        /// приходит в одну и ту же точку. Знак крена теперь чередуется, и проверяется именно
        /// это: два подряд отрыва обязаны увести корпус в разные стороны.
        /// </remarks>
        [Test]
        public void ConsecutiveTakeoffs_RollTheBodyToOppositeSides()
        {
            float first = RollDuringJump(new float3(0f, 0f, RUN_SPEED));
            float second = RollDuringJump(new float3(0f, 0f, RUN_SPEED));

            Assert.AreNotEqual(0f, first, "первый отрыв не дал крена вовсе");
            Assert.Less(first * second, 0f, "два отрыва подряд увели корпус в одну сторону");
        }

        /// <remarks>
        /// Жалоба глазами: крен появлялся на отрыве и тут же возвращался в исходный. Причина
        /// была в том, что крен отрыва складывался с качанием от походки, а качание в воздухе
        /// продолжало колебаться и весь полёт тянуло корпус обратно. Теперь качание в воздухе
        /// гаснет, а крен держится всё время полёта — это и проверяется.
        /// </remarks>
        [Test]
        public void JumpRoll_HoldsForTheWholeFlight()
        {
            float3 velocity = new float3(0f, 0f, RUN_SPEED);

            for (int frame = 0; frame < 30; frame++)
                Step(velocity, float3.zero, frame * 0.05f, false);

            float sign = 0f;

            for (int frame = 0; frame < 40; frame++)
            {
                Step(velocity, float3.zero, (30 + frame) * 0.05f, true);

                if (frame < 10)
                    continue;

                if (sign == 0f)
                    sign = math.sign(_body.Roll);

                Assert.AreEqual(sign, math.sign(_body.Roll), "кадр " + frame + ": крен вернулся обратно в полёте");
                Assert.Greater(math.abs(_body.Roll), 0.02f, "кадр " + frame + ": крен рассосался в полёте");
            }
        }

        /// <remarks>
        /// Прыжок с места корпус не отклоняет: отклонение читается как «оттолкнулся на бегу
        /// с одной ноги», а стоя отталкиваться с одной ноги не с чего.
        /// </remarks>
        [Test]
        public void StandingJump_DoesNotRollTheBody()
        {
            Assert.AreEqual(0f, RollDuringJump(float3.zero), 0.001f, "прыжок с места отклонил корпус");
        }

        /// <remarks>
        /// Жалоба глазами: при прыжках и движении вперёд руки улетают слишком далеко.
        /// Так и было: беговая поза, подъём в воздухе и разведение рук складывались
        /// независимыми смещениями и вместе уводили кисть на полторы длины руки от плеча.
        /// Висящая рука такого не умеет — она поворот вектора постоянной длины.
        /// </remarks>
        [Test]
        public void ArmLongerThanTheReach_IsShortenedKeepingItsDirection()
        {
            float3 stretched = new float3(0.6f, -0.4f, 0.5f);

            float3 limited = BodyMotion.WithinArmReach(stretched, _proportions);

            Assert.AreEqual(_proportions.ArmReach, math.length(limited), 0.0001f, "рука не обрезана до своей длины");
            Assert.AreEqual(
                1f,
                math.dot(math.normalize(stretched), math.normalize(limited)),
                0.0001f,
                "обрезка увела кисть в другую сторону");
        }

        /// <remarks>
        /// Обратная половина того же правила: беговая кисть висит ближе полной длины руки
        /// намеренно — это и есть согнутый локоть, — и растягивать её до предела нельзя.
        /// </remarks>
        [Test]
        public void ArmWithinTheReach_RemainsUntouched()
        {
            float3 bent = new float3(0.1f, -0.2f, 0.05f);

            Assert.AreEqual(bent, BodyMotion.WithinArmReach(bent, _proportions));
        }

        /// <remarks>
        /// Дыхание обязано быть видно ровно в покое: в движении его перекрывает качание
        /// от походки, а в воздухе оно спорит с разведением рук. Скорость в игре одна,
        /// поэтому «в движении» — это единственный игровой случай движения.
        /// </remarks>
        [Test]
        public void Standing_BreathesAndMovingDoesNot()
        {
            Assert.Greater(HipTravelOver(float3.zero, 120), 0.001f, "в покое таз стоит колом");

            _body = new BodyMotion();

            float3 velocity = new float3(0f, 0f, RUN_SPEED);

            Assert.AreEqual(0f, HipTravelOverBreathOnly(velocity, 120), 0.0001f, "в движении дыхание не погашено");
        }

        /// <remarks>
        /// Жалоба глазами: в прыжке и в падении кисти надо разводить шире и поднимать выше.
        /// Разведение само по себе кисть не поднимает — оно уводит её вбок, — поэтому подъём
        /// задан отдельным числом, и проверяются обе оси сразу.
        /// </remarks>
        [Test]
        public void Airborne_RaisesAndSpreadsTheHands()
        {
            for (int frame = 0; frame < 60; frame++)
                Step(float3.zero, float3.zero, 0f, false);

            float groundedHeight = _body.LeftHand.y;
            float groundedSide = math.abs(_body.LeftHand.x);

            for (int frame = 0; frame < 60; frame++)
                Step(new float3(0f, -2f, 0f), float3.zero, 0f, true);

            Assert.Greater(_body.LeftHand.y, groundedHeight + 0.02f, "в воздухе кисть не поднялась");
            Assert.Greater(math.abs(_body.LeftHand.x), groundedSide + 0.02f, "в воздухе кисть не развелась шире");
        }

        /// <summary>Установившийся крен корпуса в полёте после отрыва с заданной скоростью.</summary>
        private float RollDuringJump(float3 velocity)
        {
            for (int frame = 0; frame < 30; frame++)
                Step(velocity, float3.zero, frame * 0.05f, false);

            for (int frame = 0; frame < 30; frame++)
                Step(velocity, float3.zero, (30 + frame) * 0.05f, true);

            return _body.Roll;
        }

        /// <summary>Размах хода таза за отведённые кадры.</summary>
        private float HipTravelOver(float3 velocity, int frames)
        {
            float lowest = float.MaxValue;
            float highest = float.MinValue;

            for (int frame = 0; frame < frames; frame++)
            {
                Step(velocity, float3.zero, 0f, false);

                lowest = math.min(lowest, _body.HipDrop);
                highest = math.max(highest, _body.HipDrop);
            }

            return highest - lowest;
        }

        /// <summary>
        /// Тот же размах, но с погашенным качанием от походки: фаза стоит на месте,
        /// поэтому остаётся только дыхание.
        /// </summary>
        private float HipTravelOverBreathOnly(float3 velocity, int frames)
        {
            float lowest = float.MaxValue;
            float highest = float.MinValue;

            for (int frame = 0; frame < frames; frame++)
            {
                _body.Update(
                    float3.zero,
                    quaternion.identity,
                    float2.zero,
                    false,
                    velocity,
                    0.25f,
                    false,
                    _proportions,
                    FRAME,
                    _settings);

                lowest = math.min(lowest, _body.HipDrop);
                highest = math.max(highest, _body.HipDrop);
            }

            return highest - lowest;
        }

        private void Step(float3 velocity, float3 root, float gaitPhase, bool isAirborne)
        {
            _body.Update(root, quaternion.identity, float2.zero, false, velocity, gaitPhase, isAirborne, _proportions, FRAME, _settings);
        }

        /// <summary>Гоняет кадры на месте с заданным взглядом и отдаёт доворот головы.</summary>
        private float HeadYawAfterLooking(float lookYaw, float bodyYaw, bool isCombatMode, int frames)
        {
            LookFor(new float2(lookYaw, 0f), bodyYaw, isCombatMode, frames);

            return _body.HeadYaw;
        }

        /// <summary>Тот же прогон, но отдаёт наклон головы.</summary>
        private float HeadPitchAfterLooking(float lookPitch, bool isCombatMode, int frames)
        {
            LookFor(new float2(0f, lookPitch), 0f, isCombatMode, frames);

            return _body.HeadPitch;
        }

        private void LookFor(float2 look, float bodyYaw, bool isCombatMode, int frames)
        {
            quaternion rotation = quaternion.RotateY(bodyYaw);

            for (int frame = 1; frame <= frames; frame++)
                _body.Update(float3.zero, rotation, look, isCombatMode, float3.zero, 0f, false, _proportions, FRAME, _settings);
        }
    }
}
