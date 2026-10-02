using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Characters
{
    /// <summary>
    /// Шагатель на любом числе ног: двуногий шагает как до обобщения, четвероногий держит
    /// опору своей походки, а походка меняется по скорости без дребезга.
    /// </summary>
    /// <remarks>
    /// Замеры двуногого взяты из <c>.claude/docs/locomotion-debug-log.md</c> (запись J):
    /// 6.0 шага в секунду вперёд, 5.0 вбок, длина шага 1.30 м на игровых 6 м/с. Это те
    /// числа, которые пользователь принял глазами, поэтому тест стережёт именно их,
    /// а не формулу, из которой они получаются.
    ///
    /// Четвероногий здесь условный: две пары ног с пропорциями двуногого, разнесённые вдоль
    /// корпуса. Походки — те, что решил пользователь 2026-09-26: обычная диагональная,
    /// где на земле всегда половина ног по диагонали, и быстрая, где передняя пара
    /// и задняя отталкиваются по очереди. Правило «на земле половина ног» от формы ног
    /// не зависит; настоящая арматура проверяется в <see cref="WerewolfLegsAssetTests"/>.
    /// </remarks>
    [TestFixture]
    public sealed class CreatureGaitTests
    {
        private const float FRAME = 1f / 60f;
        private const float RUN_SPEED = 6f;
        private const float ANKLE_HEIGHT = 0.125f;
        private const float HIP_HEIGHT = 0.5f;
        private const float SHOULDER_HEIGHT = 1.125f;
        private const float SHOULDER_HALF_WIDTH = 0.15625f;
        private const float ARM_REST_LENGTH = 0.5f;

        /// <summary>Насколько пояса разнесены от корня вперёд и назад.</summary>
        private const float PAIR_OFFSET = 0.6f;

        private const float WALK_SPEED = 1.5f;
        private const float TROT_SPEED = 4f;
        private const float TROT_THRESHOLD = 2.5f;
        private const float SWITCH_MARGIN = 0.3f;

        /// <summary>Сколько кадров в начале прогона не считается: стопы расходятся из стойки.</summary>
        private const int WARMUP_FRAMES = 60;

        private MovementTestWorld _world;
        private CharacterAnimationSettings _settings;
        private CharacterProportions _body;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _settings = CharacterAnimationSettings.CreateDefault();
            _body = CharacterProportions.From(
                1f,
                ANKLE_HEIGHT,
                HIP_HEIGHT,
                SHOULDER_HEIGHT,
                SHOULDER_HALF_WIDTH,
                ARM_REST_LENGTH,
                _settings
            );
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
            Object.DestroyImmediate(_settings);
        }

        [TestCase(0f, 1f, 6.0f, "вперёд")]
        [TestCase(1f, 0f, 5.0f, "вбок")]
        public void Biped_KeepsTheAcceptedCadence(float directionX, float directionZ, float expected, string motion)
        {
            FootPlacement feet = new FootPlacement();
            float3 direction = new float3(directionX, 0f, directionZ);
            int lifts = 0;
            int measuredFrames = 0;
            bool[] wasPlanted = new bool[feet.LegCount];

            for (int frame = 0; frame <= 300; frame++)
            {
                float3 root = MovementTestWorld.GroundPosition(0f, 0f) + direction * (frame * FRAME * RUN_SPEED);

                feet.Update(root, quaternion.identity, _body, true, FRAME, _world, _settings);

                if (frame > WARMUP_FRAMES)
                {
                    lifts += CountLifts(feet, wasPlanted);
                    measuredFrames++;
                }

                Remember(feet, wasPlanted);
            }

            Assert.AreEqual(expected, lifts / (measuredFrames * FRAME), 0.1f, motion + ": частота шагов ушла от принятой");
        }

        [Test]
        public void Biped_KeepsTheAcceptedStepLength()
        {
            float stepLength = 2f * FootStepper.HalfStepLengthOf(RUN_SPEED, _body, _settings.Legs.SwingShare, _settings);

            Assert.AreEqual(1.30f, stepLength, 0.01f, "длина шага на игровой скорости ушла от принятой");
        }

        [Test]
        public void GaitSet_SwitchesUpAtTheThresholdAndDownOnlyBelowTheMargin()
        {
            GaitSet gaits = QuadrupedGaits();

            Assert.AreEqual(0, gaits.Select(0, TROT_THRESHOLD - 0.01f), "рысь включилась раньше порога");
            Assert.AreEqual(1, gaits.Select(0, TROT_THRESHOLD), "рысь не включилась на пороге");
            Assert.AreEqual(1, gaits.Select(1, TROT_THRESHOLD - SWITCH_MARGIN * 0.5f), "рысь выключилась внутри запаса");
            Assert.AreEqual(0, gaits.Select(1, TROT_THRESHOLD - SWITCH_MARGIN - 0.01f), "рысь не выключилась ниже запаса");
        }

        [Test]
        public void GaitSet_SkipsGaitsInBothDirections()
        {
            GaitSet gaits = new GaitSet(
                SWITCH_MARGIN,
                new Gait("Walk", 0f, 0.22f, 1, 0f, 0.5f),
                new Gait("Trot", 2f, 0.4f, 2, 0f, 0.5f),
                new Gait("Gallop", 5f, 0.4f, 2, 0f, 0.5f)
            );

            Assert.AreEqual(2, gaits.Select(0, 6f), "с места в галоп прошли не сразу");
            Assert.AreEqual(0, gaits.Select(2, 0f), "из галопа в покой вернулись не сразу");
        }

        [Test]
        public void OddNumberOfLegs_IsRejected()
        {
            GaitSet tripod = new GaitSet(SWITCH_MARGIN, new Gait("Walk", 0f, 0.3f, 1, 0f, 0.33f, 0.66f));

            Assert.Throws<ArgumentException>(() => new FootPlacement(tripod));
        }

        [TestCase(WALK_SPEED, 0, 2, "диагональная")]
        [TestCase(TROT_SPEED, 1, 2, "парами")]
        public void Quadruped_KeepsItsGaitSupport(float speed, int expectedGait, int minPlanted, string gait)
        {
            FootPlacement feet = new FootPlacement(QuadrupedGaits());
            LegPairLayout[] pairs = QuadrupedPairs();
            bool[] wasPlanted = new bool[feet.LegCount];
            int[] liftsPerLeg = new int[feet.LegCount];

            for (int frame = 0; frame <= 360; frame++)
            {
                float3 root = MovementTestWorld.GroundPosition(0f, frame * FRAME * speed);

                feet.Update(root, quaternion.identity, pairs, true, FRAME, _world, _settings);

                int planted = 0;

                for (int leg = 0; leg < feet.LegCount; leg++)
                {
                    if (feet.IsPlanted(leg))
                        planted++;

                    if (wasPlanted[leg] && feet.IsPlanted(leg) == false)
                        liftsPerLeg[leg]++;
                }

                Remember(feet, wasPlanted);

                if (frame <= WARMUP_FRAMES)
                    continue;

                Assert.AreEqual(expectedGait, feet.GaitIndex, gait + ": на кадре " + frame + " идёт не та походка");
                Assert.GreaterOrEqual(planted, minPlanted, gait + ": на кадре " + frame + " на земле " + planted + " ног");

                AssertLegsWithinReach(feet, pairs, gait + ", кадр " + frame);
            }

            for (int leg = 0; leg < feet.LegCount; leg++)
                Assert.GreaterOrEqual(liftsPerLeg[leg], 5, gait + ": нога " + leg + " почти не шагала");
        }

        /// <remarks>
        /// Скорость видимого тела гуляет всегда: её считают по смещению сглаженного
        /// объекта. Здесь она колеблется вокруг порога рыси на треть запаса — ровно тот
        /// случай, на котором без гистерезиса существо меняло бы походку каждый кадр.
        /// </remarks>
        [Test]
        public void Quadruped_SpeedJitteringAtTheThreshold_DoesNotFlipGaits()
        {
            const int MIN_FRAMES_BETWEEN_SWITCHES = 30;

            FootPlacement feet = new FootPlacement(QuadrupedGaits());
            LegPairLayout[] pairs = QuadrupedPairs();
            float3 root = MovementTestWorld.GroundPosition(0f, 0f);
            int previousGait = 0;
            int lastSwitch = -MIN_FRAMES_BETWEEN_SWITCHES;
            int switches = 0;

            for (int frame = 0; frame <= 360; frame++)
            {
                float jitter = frame % 2 == 0 ? SWITCH_MARGIN / 3f : -SWITCH_MARGIN / 3f;
                float speed = frame < 30 ? TROT_THRESHOLD - SWITCH_MARGIN * 2f : TROT_THRESHOLD + jitter;

                root.z += speed * FRAME;
                feet.Update(root, quaternion.identity, pairs, true, FRAME, _world, _settings);

                if (feet.GaitIndex == previousGait)
                    continue;

                Assert.GreaterOrEqual(frame - lastSwitch, MIN_FRAMES_BETWEEN_SWITCHES, "походка сменилась снова через " + (frame - lastSwitch) + " кадров");

                previousGait = feet.GaitIndex;
                lastSwitch = frame;
                switches++;
            }

            Assert.LessOrEqual(switches, 1, "на пороге походка переключалась " + switches + " раз");
        }

        [Test]
        public void Quadruped_ChangingSpeed_ChangesGaitAndKeepsStepping()
        {
            FootPlacement feet = new FootPlacement(QuadrupedGaits());
            LegPairLayout[] pairs = QuadrupedPairs();
            float3 root = MovementTestWorld.GroundPosition(0f, 0f);
            bool sawTrot = false;
            bool[] wasPlanted = new bool[feet.LegCount];
            int liftsAfterReturn = 0;

            for (int frame = 0; frame <= 540; frame++)
            {
                float speed = frame >= 180 && frame < 360 ? TROT_SPEED : WALK_SPEED;

                root.z += speed * FRAME;
                feet.Update(root, quaternion.identity, pairs, true, FRAME, _world, _settings);

                if (feet.GaitIndex == 1)
                    sawTrot = true;

                if (frame >= 420)
                {
                    Assert.AreEqual(0, feet.GaitIndex, "на кадре " + frame + " не вернулся в шаг");

                    liftsAfterReturn += CountLifts(feet, wasPlanted);
                }

                Remember(feet, wasPlanted);
            }

            Assert.IsTrue(sawTrot, "на скорости рыси походка не сменилась");
            Assert.GreaterOrEqual(liftsAfterReturn, 4, "после возврата в шаг ноги перестали шагать");
        }

        /// <summary>
        /// Обычная и быстрая походки условного четвероногого. Ноги по порядку: передние левая
        /// и правая, задние левая и правая.
        /// </summary>
        private static GaitSet QuadrupedGaits()
        {
            return new GaitSet(
                SWITCH_MARGIN,
                new Gait("Trot", 0f, 0.5f, 2, 0f, 0.5f, 0.5f, 0f),
                new Gait("Bound", TROT_THRESHOLD, 0.5f, 2, 0f, 0f, 0.5f, 0.5f)
            );
        }

        private LegPairLayout[] QuadrupedPairs()
        {
            return new[]
            {
                new LegPairLayout(PAIR_OFFSET, _body),
                new LegPairLayout(-PAIR_OFFSET, _body)
            };
        }

        private static int CountLifts(FootPlacement feet, bool[] wasPlanted)
        {
            int lifts = 0;

            for (int leg = 0; leg < feet.LegCount; leg++)
            {
                if (wasPlanted[leg] && feet.IsPlanted(leg) == false)
                    lifts++;
            }

            return lifts;
        }

        private static void Remember(FootPlacement feet, bool[] wasPlanted)
        {
            for (int leg = 0; leg < feet.LegCount; leg++)
                wasPlanted[leg] = feet.IsPlanted(leg);
        }

        /// <summary>
        /// То же главное правило ног, что у двуногого: стопа ниже своего сустава и не дальше
        /// длины ноги от него.
        /// </summary>
        /// <remarks>
        /// Половина наименьшего разведения прибавлена к пределу по той же причине, что
        /// в <see cref="FootPlacementTests"/>: страховка от слияния стоп сильнее предела ноги
        /// и имеет право вытолкнуть стопу на столько наружу.
        /// </remarks>
        private void AssertLegsWithinReach(FootPlacement feet, LegPairLayout[] pairs, string message)
        {
            for (int leg = 0; leg < feet.LegCount; leg++)
            {
                CharacterProportions body = pairs[leg / 2].Body;
                float3 hip = feet.HipOf(leg / 2);
                float3 foot = feet.FootOf(leg);
                float limit = body.LegReach + body.MinFootSeparation * 0.5f + 0.001f;

                Assert.LessOrEqual(foot.y, hip.y - body.FootClearance + 0.001f, message + ": стопа " + leg + " выше сустава");
                Assert.LessOrEqual(math.distance(hip, foot), limit, message + ": стопа " + leg + " дальше длины ноги");
            }
        }
    }
}
