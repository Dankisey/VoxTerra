using _Project.Code.Shared.EntitasCore;
using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Characters
{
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

        private const float PAIR_OFFSET_FROM_ROOT = 0.6f;

        private const float WALK_SPEED = 1.5f;
        private const float TROT_SPEED = 4f;
        private const float TROT_THRESHOLD = 2.5f;
        private const float SWITCH_MARGIN = 0.3f;

        private const int WARMUP_FRAMES = 60;

        private MovementTestWorld _world;
        private CharacterAnimationSettings _settings;
        private CharacterProportions _body;
        private readonly CharacterAnimationSettingsFactory _characterAnimationSettingsFactory;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly FootCadence _footCadence;
        private readonly BonePlacement _bonePlacement = new BonePlacement();
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CreatureGaitTests()
        {
            _characterAnimationSettingsFactory = _testComposition.Get<CharacterAnimationSettingsFactory>();
            _characterProportionCalculator = _testComposition.Get<CharacterProportionCalculator>();
            _footCadence = _testComposition.Get<FootCadence>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _settings = _characterAnimationSettingsFactory.CreateDefault();
            _body = _characterProportionCalculator.From(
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

        [TestCase(0f, 1f, 6.0f, "forward")]
        [TestCase(1f, 0f, 9.25f, "sideways")]
        public void Biped_KeepsTheAcceptedCadence(float directionX, float directionZ, float expected, string motion)
        {
            FootPlacement feet = new FootPlacement(
                footCadenceDependency: _footCadence,
                footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(),
                footLegIndicesDependency: _testComposition.Get<FootLegIndices>(),
                footMotionDependency: _testComposition.Get<FootMotion>(),
                footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                footPairTargetsDependency: _testComposition.Get<FootPairTargets>(),
                footReachDependency: _testComposition.Get<FootReach>(),
                footReachLimitDependency: _testComposition.Get<FootReachLimit>(),
                footStepperDependency: _testComposition.Get<FootStepper>(),
                footTurnRulesDependency: _testComposition.Get<FootTurnRules>(),
                movementStepDependency: _testComposition.Get<MovementStep>(),
                pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(),
                stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(),
                bonePlacementDependency: _bonePlacement,
                dodgePoseDependency: _dodgePose
            );
            float3 direction = new float3(directionX, 0f, directionZ);
            int lifts = 0;
            int measuredFrames = 0;
            bool[] wasPlanted = new bool[feet.LegCount];

            for (int frame = 0; frame <= 300; frame++)
            {
                float3 root = new GroundPositionFinder().At(0f, 0f) + direction * (frame * FRAME * RUN_SPEED);

                feet.Update(root, quaternion.identity, _body, true, FRAME, _world, _settings);

                if (frame > WARMUP_FRAMES)
                {
                    lifts += CountLifts(feet, wasPlanted);
                    measuredFrames++;
                }

                Remember(feet, wasPlanted);
            }

            Assert.AreEqual(expected, lifts / (measuredFrames * FRAME), 0.1f, motion + ": step rate differs from expected");
        }

        [Test]
        public void Biped_KeepsTheAcceptedStepLength()
        {
            float stepLength = 2f * _footCadence.HalfStepLengthOf(RUN_SPEED, _body, WalkingStride, _settings);

            Assert.AreEqual(1.30f, stepLength, 0.01f, "step length at gameplay speed differs from expected");
        }

        [Test]
        public void GaitSet_SwitchesUpAtTheThresholdAndDownOnlyBelowTheMargin()
        {
            GaitSet gaits = QuadrupedGaits();

            Assert.AreEqual(0, gaits.Select(0, TROT_THRESHOLD - 0.01f), "trot started below threshold");
            Assert.AreEqual(1, gaits.Select(0, TROT_THRESHOLD), "trot did not start at threshold");
            Assert.AreEqual(1, gaits.Select(1, TROT_THRESHOLD - SWITCH_MARGIN * 0.5f), "trot stopped inside margin");
            Assert.AreEqual(0, gaits.Select(1, TROT_THRESHOLD - SWITCH_MARGIN - 0.01f), "trot did not stop below margin");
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

            Assert.AreEqual(2, gaits.Select(0, 6f), "did not switch directly from rest to gallop");
            Assert.AreEqual(0, gaits.Select(2, 0f), "did not switch directly from gallop to rest");
        }

        [Test]
        public void OddNumberOfLegs_IsRejected()
        {
            GaitSet tripod = new GaitSet(SWITCH_MARGIN, new Gait("Walk", 0f, 0.3f, 1, 0f, 0.33f, 0.66f));

            Assert.Throws<ArgumentException>(() => new FootPlacement(tripod,
                    footCadenceDependency: _footCadence,
                    footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(),
                    footLegIndicesDependency: _testComposition.Get<FootLegIndices>(),
                    footMotionDependency: _testComposition.Get<FootMotion>(),
                    footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                    footPairTargetsDependency: _testComposition.Get<FootPairTargets>(),
                    footReachDependency: _testComposition.Get<FootReach>(),
                    footReachLimitDependency: _testComposition.Get<FootReachLimit>(),
                    footStepperDependency: _testComposition.Get<FootStepper>(),
                    footTurnRulesDependency: _testComposition.Get<FootTurnRules>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(),
                    stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(),
                    bonePlacementDependency: _bonePlacement,
                    dodgePoseDependency: _dodgePose
                ));
        }

        [TestCase(WALK_SPEED, 0, 2, "diagonal")]
        [TestCase(TROT_SPEED, 1, 2, "paired")]
        public void Quadruped_KeepsItsGaitSupport(float speed, int expectedGait, int minPlanted, string gait)
        {
            FootPlacement feet = new FootPlacement(QuadrupedGaits(),
                footCadenceDependency: _footCadence,
                footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(),
                footLegIndicesDependency: _testComposition.Get<FootLegIndices>(),
                footMotionDependency: _testComposition.Get<FootMotion>(),
                footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                footPairTargetsDependency: _testComposition.Get<FootPairTargets>(),
                footReachDependency: _testComposition.Get<FootReach>(),
                footReachLimitDependency: _testComposition.Get<FootReachLimit>(),
                footStepperDependency: _testComposition.Get<FootStepper>(),
                footTurnRulesDependency: _testComposition.Get<FootTurnRules>(),
                movementStepDependency: _testComposition.Get<MovementStep>(),
                pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(),
                stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(),
                bonePlacementDependency: _bonePlacement,
                dodgePoseDependency: _dodgePose
            );
            LegPairLayout[] pairs = QuadrupedPairs();
            bool[] wasPlanted = new bool[feet.LegCount];
            int[] liftsPerLeg = new int[feet.LegCount];

            for (int frame = 0; frame <= 360; frame++)
            {
                float3 root = new GroundPositionFinder().At(0f, frame * FRAME * speed);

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

                Assert.AreEqual(expectedGait, feet.GaitIndex, gait + ": at frame " + frame + " wrong gait");
                Assert.GreaterOrEqual(planted, minPlanted, gait + ": at frame " + frame + " grounded: " + planted + " legs");

                AssertLegsWithinReach(feet, pairs, gait + ", frame " + frame);
            }

            for (int leg = 0; leg < feet.LegCount; leg++)
                Assert.GreaterOrEqual(liftsPerLeg[leg], 5, gait + ": leg " + leg + " barely stepped");
        }

        [Test]
        public void Quadruped_SpeedJitteringAtTheThreshold_DoesNotFlipGaits()
        {
            const int MIN_FRAMES_BETWEEN_SWITCHES = 30;

            FootPlacement feet = new FootPlacement(QuadrupedGaits(),
                footCadenceDependency: _footCadence,
                footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(),
                footLegIndicesDependency: _testComposition.Get<FootLegIndices>(),
                footMotionDependency: _testComposition.Get<FootMotion>(),
                footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                footPairTargetsDependency: _testComposition.Get<FootPairTargets>(),
                footReachDependency: _testComposition.Get<FootReach>(),
                footReachLimitDependency: _testComposition.Get<FootReachLimit>(),
                footStepperDependency: _testComposition.Get<FootStepper>(),
                footTurnRulesDependency: _testComposition.Get<FootTurnRules>(),
                movementStepDependency: _testComposition.Get<MovementStep>(),
                pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(),
                stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(),
                bonePlacementDependency: _bonePlacement,
                dodgePoseDependency: _dodgePose
            );
            LegPairLayout[] pairs = QuadrupedPairs();
            float3 root = new GroundPositionFinder().At(0f, 0f);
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

                Assert.GreaterOrEqual(frame - lastSwitch, MIN_FRAMES_BETWEEN_SWITCHES, "gait switched again after " + (frame - lastSwitch) + " frames");

                previousGait = feet.GaitIndex;
                lastSwitch = frame;
                switches++;
            }

            Assert.LessOrEqual(switches, 1, "at threshold, gait switched " + switches + " times");
        }

        [Test]
        public void Quadruped_ChangingSpeed_ChangesGaitAndKeepsStepping()
        {
            FootPlacement feet = new FootPlacement(QuadrupedGaits(),
                footCadenceDependency: _footCadence,
                footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(),
                footLegIndicesDependency: _testComposition.Get<FootLegIndices>(),
                footMotionDependency: _testComposition.Get<FootMotion>(),
                footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                footPairTargetsDependency: _testComposition.Get<FootPairTargets>(),
                footReachDependency: _testComposition.Get<FootReach>(),
                footReachLimitDependency: _testComposition.Get<FootReachLimit>(),
                footStepperDependency: _testComposition.Get<FootStepper>(),
                footTurnRulesDependency: _testComposition.Get<FootTurnRules>(),
                movementStepDependency: _testComposition.Get<MovementStep>(),
                pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(),
                stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(),
                bonePlacementDependency: _bonePlacement,
                dodgePoseDependency: _dodgePose
            );
            LegPairLayout[] pairs = QuadrupedPairs();
            float3 root = new GroundPositionFinder().At(0f, 0f);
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
                    Assert.AreEqual(0, feet.GaitIndex, "at frame " + frame + " did not return to walk");

                    liftsAfterReturn += CountLifts(feet, wasPlanted);
                }

                Remember(feet, wasPlanted);
            }

            Assert.IsTrue(sawTrot, "gait did not change at trot speed");
            Assert.GreaterOrEqual(liftsAfterReturn, 4, "legs stopped stepping after returning to walk");
        }

        private GaitSet QuadrupedGaits()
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
                new LegPairLayout(PAIR_OFFSET_FROM_ROOT, _body),
                new LegPairLayout(-PAIR_OFFSET_FROM_ROOT, _body)
            };
        }

        private int CountLifts(FootPlacement feet, bool[] wasPlanted)
        {
            int lifts = 0;

            for (int leg = 0; leg < feet.LegCount; leg++)
            {
                if (wasPlanted[leg] && feet.IsPlanted(leg) == false)
                    lifts++;
            }

            return lifts;
        }

        private void Remember(FootPlacement feet, bool[] wasPlanted)
        {
            for (int leg = 0; leg < feet.LegCount; leg++)
                wasPlanted[leg] = feet.IsPlanted(leg);
        }

        private void AssertLegsWithinReach(FootPlacement feet, LegPairLayout[] pairs, string message)
        {
            for (int leg = 0; leg < feet.LegCount; leg++)
            {
                CharacterProportions body = pairs[leg / 2].Body;
                float3 hip = feet.HipOf(leg / 2);
                float3 foot = feet.FootOf(leg);
                float limit = body.LegReach + body.MinFootSeparation * 0.5f + 0.001f;

                Assert.LessOrEqual(foot.y, hip.y - body.FootClearance + 0.001f, message + ": foot " + leg + " above joint");
                Assert.LessOrEqual(math.distance(hip, foot), limit, message + ": foot " + leg + " beyond leg length");
            }
        }

        private StrideShape WalkingStride => new StrideShape(_settings.Legs.SwingShare, _settings.Legs.MaxSwingTicks * SimulationTime.TICK_DELTA, _settings.Legs.RelativeStepLength);
    }
}
