using _Project.Code.Shared.EntitasCore;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class FootPlacementTests
    {
        private const float ANKLE_HEIGHT = 0.125f;
        private const float HIP_HEIGHT = 0.5f;
        private const float SHOULDER_HEIGHT = 1.125f;
        private const float SHOULDER_HALF_WIDTH = 0.15625f;
        private const float ARM_REST_LENGTH = 0.5f;
        private const float FRAME = 1f / 60f;
        private const float WALK_SPEED = 2f;
        private const float RUN_SPEED = 6f;
        private const float SPRINT_SPEED = 8f;
        private const bool IS_RUNNING = true;
        private const bool IS_WALKING = false;
        private const float GAIT_WARMUP_SECONDS = 1f;
        private const float GAIT_SAMPLE_SECONDS = 3f;

        private const float CRAWL_SPEED = 0.5f;

        private const float GROUND_TOLERANCE = 0.2f;

        private MovementTestWorld _world;
        private CharacterAnimationSettings _settings;
        private CharacterProportions _body;
        private FootPlacement _feet;
        private readonly CharacterAnimationSettingsFactory _characterAnimationSettingsFactory;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly FootCadence _footCadence;
        private readonly FootGroundQuery _footGroundQuery;
        private readonly FootMotionMath _footMotionMath;
        private readonly FootReach _footReach;
        private readonly FootStepper _footStepper;
        private readonly StepLayoutCalculator _stepLayoutCalculator;
        private readonly BonePlacement _bonePlacement = new BonePlacement();
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public FootPlacementTests()
        {
            _characterAnimationSettingsFactory = _testComposition.Get<CharacterAnimationSettingsFactory>();
            _characterProportionCalculator = _testComposition.Get<CharacterProportionCalculator>();
            _footCadence = _testComposition.Get<FootCadence>();
            _footGroundQuery = _testComposition.Get<FootGroundQuery>();
            _footMotionMath = _testComposition.Get<FootMotionMath>();
            _footReach = _testComposition.Get<FootReach>();
            _footStepper = _testComposition.Get<FootStepper>();
            _stepLayoutCalculator = _testComposition.Get<StepLayoutCalculator>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _settings = _characterAnimationSettingsFactory.CreateDefault();
            _feet = new FootPlacement(
                footCadenceDependency: _footCadence,
                footGroundQueryDependency: _footGroundQuery,
                footLegIndicesDependency: _testComposition.Get<FootLegIndices>(),
                footMotionDependency: _testComposition.Get<FootMotion>(),
                footMotionMathDependency: _footMotionMath,
                footPairTargetsDependency: _testComposition.Get<FootPairTargets>(),
                footReachDependency: _footReach,
                footReachLimitDependency: _testComposition.Get<FootReachLimit>(),
                footStepperDependency: _footStepper,
                footTurnRulesDependency: _testComposition.Get<FootTurnRules>(),
                movementStepDependency: _testComposition.Get<MovementStep>(),
                pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(),
                stepLayoutCalculatorDependency: _stepLayoutCalculator,
                bonePlacementDependency: _bonePlacement,
                dodgePoseDependency: _dodgePose
            );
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

        [TestCase(-1)]
        [TestCase(2)]
        public void ReadLeg_RejectsIndicesOutsideTheWalker(int leg)
        {
            Assert.Throws<System.IndexOutOfRangeException>(() => _feet.FootOf(leg));
            Assert.Throws<System.IndexOutOfRangeException>(() => _feet.FootYawOf(leg));
            Assert.Throws<System.IndexOutOfRangeException>(() => _feet.FootPitchOf(leg));
            Assert.Throws<System.IndexOutOfRangeException>(() => _feet.FootHomeOf(leg));
            Assert.Throws<System.IndexOutOfRangeException>(() => _feet.IsPlanted(leg));
        }

        [Test]
        public void FirstFrame_PlantsBothFeetOnTheGround()
        {
            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            Assert.AreEqual(MovementTestWorld.GROUND_HEIGHT + ANKLE_HEIGHT, _feet.LeftFoot.y, 0.0001f);
            Assert.AreEqual(MovementTestWorld.GROUND_HEIGHT + ANKLE_HEIGHT, _feet.RightFoot.y, 0.0001f);
            Assert.AreEqual(-_settings.Legs.StanceHalfWidth, _feet.LeftFoot.x, 0.0001f);
            Assert.AreEqual(_settings.Legs.StanceHalfWidth, _feet.RightFoot.x, 0.0001f);
        }

        [Test]
        public void PlantedFoot_DoesNotMoveAtAll()
        {
            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            float3 plantedLeft = _feet.LeftFoot;
            float3 plantedRight = _feet.RightFoot;

            for (int frame = 1; frame <= 5; frame++)
                Step(new GroundPositionFinder().At(0f, frame * 0.01f), 0f);

            Assert.IsTrue(math.all(plantedLeft == _feet.LeftFoot), "left foot moved");
            Assert.IsTrue(math.all(plantedRight == _feet.RightFoot), "right foot moved");
        }

        [Test]
        public void PlantedFoot_KeepsItsYaw()
        {
            float3 root = new GroundPositionFinder().At(0f, 0f);

            Step(root, 0f);

            float plantedYaw = _feet.LeftYaw;

            Assert.IsTrue(_feet.IsLeftPlanted);

            Step(root, 20f);

            if (_feet.IsLeftPlanted)
                Assert.AreEqual(plantedYaw, _feet.LeftYaw, 0.0001f);
        }

        [Test]
        public void WalkingPastTheThreshold_StartsAStep()
        {
            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            float3 plantedLeft = _feet.LeftFoot;
            float3 plantedRight = _feet.RightFoot;

            Walk(WALK_SPEED, 1.5f);

            bool leftMoved = math.any(plantedLeft != _feet.LeftFoot);
            bool rightMoved = math.any(plantedRight != _feet.RightFoot);

            Assert.IsTrue(leftMoved || rightMoved, "neither foot stepped");
        }

        [Test]
        public void Walking_NeverSwingsBothFeetAtOnce()
        {
            const int SETTLE_FRAMES = 30;

            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            for (int frame = 1; frame <= 180; frame++)
            {
                Step(new GroundPositionFinder().At(0f, frame * FRAME * WALK_SPEED), 0f);

                if (frame <= SETTLE_FRAMES)
                    continue;

                Assert.IsTrue(_feet.IsLeftPlanted || _feet.IsRightPlanted, "frame " + frame + ": both feet in swing");
            }
        }

        [Test]
        public void Running_KeepsFeetNearTheBody()
        {
            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            for (int frame = 1; frame <= 300; frame++)
            {
                float3 root = new GroundPositionFinder().At(0f, frame * FRAME * RUN_SPEED);

                Step(root, 0f);

                AssertWithinLegReach(root, _feet.LeftFoot, "left, frame " + frame);
                AssertWithinLegReach(root, _feet.RightFoot, "right, frame " + frame);
            }
        }

        [Test]
        public void StepLength_GrowsWithSpeed()
        {
            float usable = _footReach.UsableStepReachOf(_footReach.MaxStepReachOf(_body), _settings);
            float crawl = _footCadence.HalfStepLengthOf(CRAWL_SPEED, _body, WalkingStride, _settings);
            float run = _footCadence.HalfStepLengthOf(RUN_SPEED, _body, WalkingStride, _settings);

            Assert.Greater(run, crawl, "running step must be longer");
            Assert.LessOrEqual(run, _footReach.MaxStepReachOf(_body) + 0.0001f, "step exceeded reach");
            Assert.AreEqual(usable, run, 0.0001f, "running step must reach allowed limit");
            Assert.GreaterOrEqual(
                _footCadence.HalfStepLengthOf(0f, _body, WalkingStride, _settings), _settings.Legs.MinHalfStepLength - 0.0001f);
        }

        [TestCase(2f)]
        [TestCase(4f)]
        [TestCase(RUN_SPEED)]
        public void StepPeriod_IsTheLongestThatFitsTheLegReach(float speed)
        {
            float usable = _footReach.UsableStepReachOf(_footReach.MaxStepReachOf(_body), _settings);
            float period = _footCadence.StepPeriodOf(speed, _body, WalkingStride, _settings);
            float stance = period - _footCadence.SwingSecondsOf(speed, _body, WalkingStride, _settings);

            Assert.AreEqual(
                usable,
                stance * speed * 0.5f,
                0.0001f,
                "at " + speed + " m/s half-step differs from allowed reach"
            );
        }

        [TestCase(WALK_SPEED, 3f)]
        [TestCase(RUN_SPEED, 6.5f)]
        public void Cadence_StaysBelowTheMincingThreshold(float speed, float limit)
        {
            const float SECONDS = 4f;
            const float SETTLE_FRAMES = 60;

            int frames = (int)((SECONDS + SETTLE_FRAMES * FRAME) / FRAME);
            int plantings = 0;

            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;

            for (int frame = 1; frame <= frames; frame++)
            {
                Step(new GroundPositionFinder().At(0f, frame * FRAME * speed), 0f);

                if (frame > SETTLE_FRAMES)
                {
                    if (wasLeftPlanted == false && _feet.IsLeftPlanted)
                        plantings++;

                    if (wasRightPlanted == false && _feet.IsRightPlanted)
                        plantings++;
                }

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            float cadence = plantings / SECONDS;

            Assert.LessOrEqual(cadence, limit, "at " + speed + " m/s produced " + cadence.ToString("F2") + " steps/s");
        }

        [Test]
        public void Cadence_StaysCloseToTheSetting()
        {
            const float SECONDS = 2f;

            int frames = (int)(SECONDS / FRAME);
            int plantings = 0;

            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;

            for (int frame = 1; frame <= frames; frame++)
            {
                Step(new GroundPositionFinder().At(0f, frame * FRAME * WALK_SPEED), 0f);

                if (wasLeftPlanted == false && _feet.IsLeftPlanted)
                    plantings++;

                if (wasRightPlanted == false && _feet.IsRightPlanted)
                    plantings++;

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            float cadence = plantings / SECONDS;

            float expected = 2f / _footCadence.StepPeriodOf(WALK_SPEED, _body, WalkingStride, _settings);

            Assert.Greater(cadence, expected * 0.75f, "step count is well below speed requirement");
            Assert.Less(cadence, expected * 1.35f, "step count is well above speed requirement");
            Assert.LessOrEqual(cadence, _settings.Legs.MaxStepsPerSecond + 0.5f, "step rate exceeded limit");
        }

        [Test]
        public void Walking_AlwaysKeepsAFootOnTheGround()
        {
            GaitContacts contacts = ContactsOverSteadyGait(WALK_SPEED, IS_WALKING);

            Assert.That(contacts.FlightFrames, Is.Zero, "a walker left the ground with both feet");
            Assert.That(contacts.DoubleSupportFrames, Is.GreaterThan(0), "a walker never stood on both feet between steps");
        }

        [Test]
        public void Running_LeavesTheGroundWithBothFeetBetweenSteps()
        {
            GaitContacts contacts = ContactsOverSteadyGait(SPRINT_SPEED, IS_RUNNING);

            Assert.That(contacts.FlightFrames, Is.GreaterThan(0), "a runner never left the ground with both feet");
            Assert.That(contacts.DoubleSupportFrames, Is.Zero, "a runner stood on both feet between steps");
        }

        [Test]
        public void CeilingAboveTheHead_NeverBecomesGround()
        {
            _world.PlaceBlocksInBox(
                new int3(-4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 3, -4),
                new int3(4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 3, 4),
                BlockType.Stone
            );

            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            for (int frame = 1; frame <= 120; frame++)
            {
                float3 root = new GroundPositionFinder().At(0f, frame * FRAME * RUN_SPEED * 0.2f);

                Step(root, 0f);

                float limit = root.y + HIP_HEIGHT - _body.FootClearance;

                Assert.LessOrEqual(_feet.LeftFoot.y, limit + 0.0001f, "frame " + frame + ": left foot rose above pelvis");
            }
        }

        [Test]
        public void StandingOnAStepEdge_DoesNotOscillate()
        {
            _world.PlaceBlocksInBox(
                new int3(0, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, -4),
                new int3(4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 4),
                BlockType.Stone
            );

            float3 root = new float3(0f, MovementTestWorld.GROUND_HEIGHT + 1f, 0.5f);

            Step(root, 0f);

            float3 settledLeft = _feet.LeftFoot;
            float3 settledRight = _feet.RightFoot;

            for (int frame = 1; frame <= 120; frame++)
            {
                Step(root, 0f);

                Assert.AreEqual(settledLeft.y, _feet.LeftFoot.y, 0.0001f, "frame " + frame + ": left foot jumped in height");
                Assert.AreEqual(settledRight.y, _feet.RightFoot.y, 0.0001f, "frame " + frame + ": right foot jumped in height");
            }
        }

        [Test]
        public void Feet_NeverCrossEachOther()
        {
            float3 root = new GroundPositionFinder().At(0f, 0f);

            Step(root, 0f);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;
            int checkedPlantings = 0;

            for (int frame = 1; frame <= 240; frame++)
            {
                float yaw = frame * 3f;

                Step(root, yaw);

                quaternion rotation = quaternion.RotateY(math.radians(yaw));
                float3 localLeft = math.mul(math.inverse(rotation), _feet.LeftFoot - root);
                float3 localRight = math.mul(math.inverse(rotation), _feet.RightFoot - root);

                if (wasLeftPlanted == false && _feet.IsLeftPlanted)
                {
                    Assert.Less(localLeft.x, localRight.x, "frame " + frame + ": left foot crossed right");
                    checkedPlantings++;
                }

                if (wasRightPlanted == false && _feet.IsRightPlanted)
                {
                    Assert.Greater(localRight.x, localLeft.x, "frame " + frame + ": right foot crossed left");
                    checkedPlantings++;
                }

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.Greater(checkedPlantings, 0, "neither foot moved during 240 turning frames");
        }

        [Test]
        public void JumpAndLanding_MoveFeetSmoothly()
        {
            float limit = _footReach.MaxStepReachOf(_body) + _settings.Legs.SwingArcHeight + _body.LegReach;

            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            float3 previousLeft = _feet.LeftFoot;
            float3 previousRight = _feet.RightFoot;

            for (int frame = 1; frame <= 120; frame++)
            {
                float height = math.sin(frame * FRAME * 3f) * 2f;

                Step(new GroundPositionFinder().At(0f, 0f) + new float3(0f, math.max(0f, height), 0f), 0f);

                Assert.LessOrEqual(math.distance(previousLeft, _feet.LeftFoot), limit, "left, frame " + frame);
                Assert.LessOrEqual(math.distance(previousRight, _feet.RightFoot), limit, "right, frame " + frame);

                previousLeft = _feet.LeftFoot;
                previousRight = _feet.RightFoot;
            }
        }

        [Test]
        public void TurningInPlace_StepsOver()
        {
            float3 root = new GroundPositionFinder().At(0f, 0f);

            Step(root, 0f);

            float3 plantedLeft = _feet.LeftFoot;

            for (int frame = 1; frame <= 90; frame++)
                Step(root, 180f);

            Assert.IsTrue(math.any(plantedLeft != _feet.LeftFoot), "foot stayed in place after turning around");
            Assert.Greater(_feet.LeftFoot.x, 0f, "foot did not move to its own side");
        }

        [Test]
        public void TurningInPlace_DoesNotLeaveAPlantedFootBehindTheBody()
        {
            const float TURN_DEGREES_PER_FRAME = 6f;
            const float BEHIND_BODY_DEGREES = 90f;

            float3 root = new GroundPositionFinder().At(0f, 0f);
            float largestPlantedDrift = 0f;

            Step(root, 0f);

            for (int frame = 1; frame <= 120; frame++)
            {
                float bodyYaw = math.radians(frame * TURN_DEGREES_PER_FRAME);

                Step(root, math.degrees(bodyYaw));

                if (_feet.IsLeftPlanted)
                    largestPlantedDrift = math.max(largestPlantedDrift, math.abs(_footMotionMath.WrappedAngle(bodyYaw - _feet.LeftYaw)));

                if (_feet.IsRightPlanted)
                    largestPlantedDrift = math.max(largestPlantedDrift, math.abs(_footMotionMath.WrappedAngle(bodyYaw - _feet.RightYaw)));
            }

            Assert.Less(
                math.degrees(largestPlantedDrift),
                BEHIND_BODY_DEGREES,
                "planted foot moved behind body by " + math.degrees(largestPlantedDrift).ToString("F1") + " degrees"
            );
        }

        [Test]
        public void RootJump_ResetsPlacement()
        {
            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            float3 jumped = new GroundPositionFinder().At(20f, 20f);

            Step(jumped, 0f);

            Assert.AreEqual(jumped.x - _settings.Legs.StanceHalfWidth, _feet.LeftFoot.x, 0.0001f);
            Assert.AreEqual(jumped.z, _feet.LeftFoot.z, 0.0001f);
            Assert.AreEqual(jumped.x + _settings.Legs.StanceHalfWidth, _feet.RightFoot.x, 0.0001f);
        }

        [Test]
        public void Running_NeverPutsAFootInsideASolidBlock()
        {
            _world.PlaceBlocksInBox(
                new int3(-4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 1),
                new int3(20, MovementTestWorld.FLAT_SURFACE_HEIGHT + 3, 1),
                BlockType.Stone
            );

            Step(new GroundPositionFinder().At(-3f, 0.5f), 90f);

            for (int frame = 1; frame <= 180; frame++)
            {
                Step(new GroundPositionFinder().At(-3f + frame * FRAME * RUN_SPEED, 0.5f), 90f);

                AssertOutsideSolid(_feet.LeftFoot, "left, frame " + frame);
                AssertOutsideSolid(_feet.RightFoot, "right, frame " + frame);
            }
        }

        [Test]
        public void WithoutGround_TucksFeetAndDoesNotStep()
        {
            float3 high = new float3(0f, MovementTestWorld.GROUND_HEIGHT + 10f, 0f);

            Step(high, 0f);

            for (int frame = 1; frame <= 30; frame++)
            {
                Step(high, 0f);

                Assert.IsFalse(_feet.IsStepping, "frame " + frame + ": foot swing started in air");
            }

            Assert.IsTrue(_feet.IsAirborne);
            Assert.AreEqual(high.y + HIP_HEIGHT - _body.LegDrop * _settings.Legs.AirTuckShare, _feet.LeftFoot.y, 0.02f);
        }

        [Test]
        public void Landing_SettlesFeetOnTheGround()
        {
            float3 high = new float3(0f, MovementTestWorld.GROUND_HEIGHT + 10f, 0f);

            Step(high, 0f);

            for (int frame = 1; frame <= 30; frame++)
                Step(high, 0f);

            for (int frame = 1; frame <= 30; frame++)
                Step(new GroundPositionFinder().At(0f, 0f), 0f);

            Assert.IsFalse(_feet.IsAirborne, "landing did not finish");
            Assert.IsTrue(_feet.IsLeftPlanted && _feet.IsRightPlanted, "feet did not touch ground");
            Assert.AreEqual(MovementTestWorld.GROUND_HEIGHT + ANKLE_HEIGHT, _feet.LeftFoot.y, 0.0001f);
        }

        [Test]
        public void JumpWhileRunning_KeepsSteppingAfterLanding()
        {
            int frame = 0;

            Step(RunPosition(frame), 0f);

            for (int air = 1; air <= 20; air++)
            {
                frame++;
                Step(RunPosition(frame) + new float3(0f, 2f, 0f), 0f);
            }

            Assert.IsTrue(_feet.IsAirborne, "airborne phase did not start");

            int plantings = 0;
            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;

            for (int ground = 1; ground <= 90; ground++)
            {
                frame++;
                Step(RunPosition(frame), 0f);

                if (wasLeftPlanted == false && _feet.IsLeftPlanted)
                    plantings++;

                if (wasRightPlanted == false && _feet.IsRightPlanted)
                    plantings++;

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.IsFalse(_feet.IsAirborne, "airborne mode remained after landing");
            Assert.GreaterOrEqual(plantings, 2, "feet stopped stepping after landing");
        }

        [Test]
        public void Airborne_KeepsFeetWithinReachOfTheBody()
        {
            int frame = 0;

            Step(RunPosition(frame), 0f);

            for (int air = 1; air <= 40; air++)
            {
                frame++;

                float3 root = RunPosition(frame) + new float3(0f, 3f, 0f);

                Step(root, 0f);

                Assert.LessOrEqual(
                    math.distance(root + new float3(0f, HIP_HEIGHT, 0f), _feet.LeftFoot),
                    _body.LegReach + 0.001f,
                    "left, frame " + air
                );
            }
        }

        [Test]
        public void Takeoff_ShortensAStretchedLegToTheStandingLengthOverTime()
        {
            const int runFrames = 60;
            const int airFrames = 30;
            const float risePerFrame = 0.1f;
            const float stretchMargin = 0.05f;
            const float tolerance = 0.001f;
            int frame = 0;

            for (; frame < runFrames; frame++)
                Step(RunPosition(frame), 0f);

            float groundLeg = LongestLegFrom(RunPosition(frame - 1));

            Assert.Greater(groundLeg, _body.LegDrop + stretchMargin, "the run did not stretch a leg beyond the standing length");

            for (int air = 1; air <= airFrames; air++, frame++)
            {
                float3 root = RunPosition(frame) + new float3(0f, air * risePerFrame, 0f);

                Step(root, 0f, false);

                float airLeg = LongestLegFrom(root);
                float secondsAfterTakeoff = (air - 1) * FRAME;
                bool isFirstAirFrame = air == 1;
                bool hasShortened = secondsAfterTakeoff >= _settings.Legs.TakeoffStretchSeconds;

                if (isFirstAirFrame)
                    Assert.Greater(airLeg, _body.LegDrop + stretchMargin, "the stretched leg snapped to the standing length at takeoff");

                if (hasShortened)
                    Assert.LessOrEqual(airLeg, _body.LegDrop + tolerance, "frame " + air + ": the leg stays longer than standing in the air");
            }
        }

        [Test]
        public void Airborne_PointsToesDownAndReturnsOnLanding()
        {
            float3 high = new float3(0f, MovementTestWorld.GROUND_HEIGHT + 10f, 0f);

            Step(high, 0f);

            for (int frame = 1; frame <= 30; frame++)
                Step(high, 0f);

            float airPitch = math.degrees(_feet.LeftPitch);

            Assert.Greater(airPitch, _settings.Legs.AirToePitchDegrees * 0.8f, "toes did not point down in air");

            for (int frame = 1; frame <= 60; frame++)
                Step(new GroundPositionFinder().At(0f, 0f), 0f);

            Assert.Less(math.degrees(_feet.LeftPitch), 2f, "toes did not recover after landing");
        }

        [Test]
        public void StandingOnAnEdge_KeepsBothFeetOnTheSupportingBlock()
        {
            _world.PlaceBlocksInBox(
                new int3(0, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 0),
                new int3(0, MovementTestWorld.FLAT_SURFACE_HEIGHT + 2, 0),
                BlockType.Stone
            );

            float3 onTop = new float3(0.5f, MovementTestWorld.GROUND_HEIGHT + 2f, 0.5f);

            Step(onTop, 0f);

            float expected = MovementTestWorld.GROUND_HEIGHT + 2f + ANKLE_HEIGHT;

            Assert.AreEqual(expected, _feet.LeftFoot.y, 0.0001f, "left foot fell past block");
            Assert.AreEqual(expected, _feet.RightFoot.y, 0.0001f, "right foot fell past block");
        }

        [Test]
        public void StepUp_FindsTheTopOfTheBlock()
        {
            _world.PlaceBlocksInBox(
                new int3(0, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 0),
                new int3(4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 4),
                BlockType.Stone
            );

            float3 onStep = new float3(2f, MovementTestWorld.GROUND_HEIGHT + 1f, 2f);

            Step(onStep, 0f);

            Assert.AreEqual(MovementTestWorld.GROUND_HEIGHT + 1f + ANKLE_HEIGHT, _feet.LeftFoot.y, 0.0001f);
        }

        [Test]
        public void Strafing_KeepsFeetUnderTheBody()
        {
            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            for (int frame = 1; frame <= 240; frame++)
            {
                float3 root = new GroundPositionFinder().At(frame * FRAME * RUN_SPEED, 0f);

                Step(root, 0f);

                AssertWithinLegReach(root, _feet.LeftFoot, "left, frame " + frame);
                AssertWithinLegReach(root, _feet.RightFoot, "right, frame " + frame);
            }
        }

        [Test]
        public void Strafing_StepsWithBothFeet()
        {
            int leftPlantings = 0;
            int rightPlantings = 0;

            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;

            for (int frame = 1; frame <= 180; frame++)
            {
                Step(new GroundPositionFinder().At(frame * FRAME * RUN_SPEED, 0f), 0f);

                if (wasLeftPlanted == false && _feet.IsLeftPlanted)
                    leftPlantings++;

                if (wasRightPlanted == false && _feet.IsRightPlanted)
                    rightPlantings++;

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.Greater(leftPlantings, 2, "trailing foot barely stepped in three seconds");
            Assert.Greater(rightPlantings, 2, "leading foot barely stepped in three seconds");
        }

        [TestCase(1f, 0f, "strafe")]
        [TestCase(0.70710678f, 0.70710678f, "diagonal")]
        public void LateralRunning_DoesNotDragAPlantedFoot(float directionX, float directionZ, string motion)
        {
            const float MAX_PLANTED_SLIDE_PER_FRAME = 0.025f;

            float3 direction = new float3(directionX, 0f, directionZ);
            float3 root = new GroundPositionFinder().At(0f, 0f);

            Step(root, 0f, true);

            float3 previousLeft = _feet.LeftFoot;
            float3 previousRight = _feet.RightFoot;
            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;
            float largestLeftSlide = 0f;
            float largestRightSlide = 0f;
            int largestLeftSlideFrame = 0;
            int largestRightSlideFrame = 0;
            float3 largestLeftFrom = float3.zero;
            float3 largestLeftTo = float3.zero;
            float3 largestRightFrom = float3.zero;
            float3 largestRightTo = float3.zero;

            for (int frame = 1; frame <= 180; frame++)
            {
                root += direction * (RUN_SPEED * FRAME);

                Step(root, 0f, true);

                float3 betweenFeet = _feet.RightFoot - _feet.LeftFoot;
                float separation = math.length(new float3(betweenFeet.x, 0f, betweenFeet.z));

                Assert.GreaterOrEqual(
                    separation,
                    _body.MinFootSeparation - 0.001f,
                    motion + ", frame " + frame + ": feet came together at " + separation.ToString("F3") + " m"
                );

                if (frame > 30 && wasLeftPlanted && _feet.IsLeftPlanted)
                {
                    float slide = math.distance(previousLeft, _feet.LeftFoot);

                    if (slide > largestLeftSlide)
                    {
                        largestLeftSlide = slide;
                        largestLeftSlideFrame = frame;
                        largestLeftFrom = previousLeft - root;
                        largestLeftTo = _feet.LeftFoot - root;
                    }
                }

                if (frame > 30 && wasRightPlanted && _feet.IsRightPlanted)
                {
                    float slide = math.distance(previousRight, _feet.RightFoot);

                    if (slide > largestRightSlide)
                    {
                        largestRightSlide = slide;
                        largestRightSlideFrame = frame;
                        largestRightFrom = previousRight - root;
                        largestRightTo = _feet.RightFoot - root;
                    }
                }

                previousLeft = _feet.LeftFoot;
                previousRight = _feet.RightFoot;
                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.LessOrEqual(
                math.max(largestLeftSlide, largestRightSlide),
                MAX_PLANTED_SLIDE_PER_FRAME,
                motion + ": left slid per frame by " + largestLeftSlide.ToString("F3")
                + " m (frame " + largestLeftSlideFrame + ", " + largestLeftFrom + " -> " + largestLeftTo
                + "), right by " + largestRightSlide.ToString("F3") + " m (frame " + largestRightSlideFrame
                + ", " + largestRightFrom + " -> " + largestRightTo + ")"
            );
        }

        [Test]
        public void SidewaysStepTargets_AreMirrorSymmetric()
        {
            float3 root = new GroundPositionFinder().At(0f, 0f);
            float3 leftHome = root + new float3(-_body.StanceHalfWidth, ANKLE_HEIGHT, 0f);
            float3 rightHome = root + new float3(_body.StanceHalfWidth, ANKLE_HEIGHT, 0f);
            float swingSeconds = _footCadence.SwingSecondsOf(RUN_SPEED, _body, WalkingStride, _settings);

            float3 rightLeading = StepTargetOf(rightHome, new float3(RUN_SPEED, 0f, 0f), root, leftHome, 1f, swingSeconds);
            float3 leftLeading = StepTargetOf(leftHome, new float3(-RUN_SPEED, 0f, 0f), root, rightHome, -1f, swingSeconds);
            float3 rightTrailing = StepTargetOf(leftHome, new float3(RUN_SPEED, 0f, 0f), root, rightHome, -1f, swingSeconds);
            float3 leftTrailing = StepTargetOf(rightHome, new float3(-RUN_SPEED, 0f, 0f), root, leftHome, 1f, swingSeconds);

            Assert.AreEqual(rightLeading.x - root.x, -(leftLeading.x - root.x), 0.0001f, "leading feet are not mirrored on X");
            Assert.AreEqual(rightLeading.z - root.z, leftLeading.z - root.z, 0.0001f, "leading feet have different spacing along body");
            Assert.AreEqual(rightTrailing.x - root.x, -(leftTrailing.x - root.x), 0.0001f, "trailing feet are not mirrored on X");
            Assert.AreEqual(rightTrailing.z - root.z, leftTrailing.z - root.z, 0.0001f, "trailing feet have different spacing along body");
        }

        private float3 StepTargetOf(float3 home, float3 velocity, float3 root, float3 otherFoot, float sideSign, float swingSeconds)
        {
            float speed = math.length(velocity);
            float reach = _footReach.StepReachOf(home, velocity, root, quaternion.identity, _body);
            float halfStep = _footCadence.HalfStepLengthOf(speed, reach, _body, WalkingStride, _settings);

            return _footStepper.StepTargetOf(
                _world,
                home,
                velocity,
                root,
                quaternion.identity,
                otherFoot,
                sideSign,
                true,
                _body,
                swingSeconds,
                halfStep,
                _stepLayoutCalculator.Of(velocity, quaternion.identity, _body, WalkingStride, _settings),
                _settings
            );
        }

        [TestCase(1f, 1f, "forward-right")]
        [TestCase(-1f, 1f, "forward-left")]
        [TestCase(1f, -1f, "backward-right")]
        [TestCase(-1f, -1f, "backward-left")]
        public void DiagonalStepTargets_KeepLeftAndRightOrder(float directionX, float directionZ, string motion)
        {
            float3 root = new GroundPositionFinder().At(0f, 0f);
            float3 leftHome = root + new float3(-_body.StanceHalfWidth, ANKLE_HEIGHT, 0f);
            float3 rightHome = root + new float3(_body.StanceHalfWidth, ANKLE_HEIGHT, 0f);
            float3 velocity = math.normalize(new float3(directionX, 0f, directionZ)) * RUN_SPEED;
            float swingSeconds = _footCadence.SwingSecondsOf(RUN_SPEED, _body, WalkingStride, _settings);

            float3 left = StepTargetOf(leftHome, velocity, root, rightHome, -1f, swingSeconds);
            float3 right = StepTargetOf(rightHome, velocity, root, leftHome, 1f, swingSeconds);

            Assert.Less(left.x, right.x, motion + ": left target is right of right target");
            Assert.GreaterOrEqual(
                math.distance(new float2(left.x, left.z), new float2(right.x, right.z)),
                _body.MinFootSeparation - 0.001f,
                motion + ": diagonal targets are too close"
            );
        }

        [Test]
        public void Stopping_StartsOneSupportRecoveryImmediately()
        {
            float3 root = new GroundPositionFinder().At(0f, 0f);
            bool foundDoubleSupport = false;

            Step(root, 0f, true);

            for (int frame = 1; frame <= 240; frame++)
            {
                root += new float3(0f, 0f, RUN_SPEED * FRAME);
                Step(root, 0f, true);

                float furthestFromHome = math.max(
                    math.distance(_feet.LeftFoot, _feet.LeftHome),
                    math.distance(_feet.RightFoot, _feet.RightHome)
                );

                if (frame > 30 && _feet.IsLeftPlanted && _feet.IsRightPlanted && furthestFromHome > 0.1f)
                {
                    foundDoubleSupport = true;
                    break;
                }
            }

            Assert.IsTrue(foundDoubleSupport, "could not capture running double support");

            float residualSpeed = _settings.Legs.MinHalfStepLength * _settings.Legs.MinStepsPerSecond * 0.5f;
            root += new float3(0f, 0f, residualSpeed * FRAME);
            Step(root, 0f, true);

            Assert.AreNotEqual(
                _feet.IsLeftPlanted,
                _feet.IsRightPlanted,
                "exactly one foot must return on first stationary frame"
            );

            bool firstFootReturned = false;

            int returnFrames = 1 + (int)math.ceil(_footCadence.SwingSecondsOf(RUN_SPEED, _body, WalkingStride, _settings) / FRAME
            );

            for (int frame = 1; frame <= returnFrames; frame++)
            {
                Step(root, 0f, true);

                Assert.IsTrue(
                    _feet.IsLeftPlanted || _feet.IsRightPlanted,
                    "return frame " + frame + ": character lost both supports"
                );

                if (_feet.IsLeftPlanted && _feet.IsRightPlanted)
                {
                    firstFootReturned = true;
                    break;
                }
            }

            Assert.IsTrue(firstFootReturned, "first foot did not return during short running swing");

            Step(root, 0f, true);

            Assert.AreNotEqual(
                _feet.IsLeftPlanted,
                _feet.IsRightPlanted,
                "second foot did not start returning with support after first landed"
            );
        }

        [Test]
        public void FastFall_KeepsFeetBelowTheHip()
        {
            const float TERMINAL_SPEED = 50f;

            float3 start = new float3(0f, MovementTestWorld.GROUND_HEIGHT + 60f, 0f);

            Step(start, 0f);

            for (int frame = 1; frame <= 60; frame++)
            {
                float3 root = start - new float3(0f, frame * FRAME * TERMINAL_SPEED, 0f);

                Step(root, 0f);

                float ceiling = root.y + HIP_HEIGHT - _body.FootClearance;

                Assert.LessOrEqual(_feet.LeftFoot.y, ceiling + 0.0001f, "left, frame " + frame);
                Assert.LessOrEqual(_feet.RightFoot.y, ceiling + 0.0001f, "right, frame " + frame);
            }
        }

        [Test]
        public void JumpAndLanding_NeverMergeTheFeet()
        {
            const float JUMP_SPEED = 9f;
            const float GRAVITY = -25f;

            float3 ground = new GroundPositionFinder().At(0f, 0f);

            Step(ground, 0f);

            float verticalSpeed = JUMP_SPEED;
            float height = 0f;

            for (int frame = 1; frame <= 120; frame++)
            {
                verticalSpeed += GRAVITY * FRAME;
                height = math.max(0f, height + verticalSpeed * FRAME);

                Step(ground + new float3(0f, height, 0f), 0f);

                AssertFeetApart("frame " + frame + ", height " + height.ToString("F2"));
            }
        }

        [Test]
        public void StandingOverALowerColumn_KeepsFeetApartAndOnTheBlock()
        {
            _world.PlaceBlocksInBox(
                new int3(-4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, -4),
                new int3(0, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 4),
                BlockType.Stone
            );

            float3 root = new float3(1.2f, MovementTestWorld.GROUND_HEIGHT + 1f, 0f);

            Step(root, 0f, true);

            for (int frame = 1; frame <= 60; frame++)
            {
                Step(root, 0f, true);

                AssertFeetApart("frame " + frame);

                Assert.GreaterOrEqual(
                    _feet.LeftFoot.y,
                    root.y - _settings.Legs.MaxFootGroundDrop - 0.0001f,
                    "frame " + frame + ": left foot fell below body support"
                );
            }
        }

        [Test]
        public void Strafing_NeverMergesTheFeet()
        {
            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            for (int frame = 1; frame <= 240; frame++)
            {
                Step(new GroundPositionFinder().At(frame * FRAME * RUN_SPEED, 0f), 0f);

                AssertFeetApart("frame " + frame);
            }
        }

        [Test]
        public void LandingWhileRunning_LiftsTheFeetOneAfterAnother()
        {
            const float JUMP_SPEED = 9f;
            const float GRAVITY = -25f;

            int frame = 0;

            Step(RunPosition(frame), 0f);

            for (int run = 1; run <= 30; run++)
            {
                frame++;
                Step(RunPosition(frame), 0f, true);
            }

            float verticalSpeed = JUMP_SPEED;
            float height = 0f;
            bool hasLanded = false;
            int lastLiftFrame = -100;
            int lifts = 0;

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;

            for (int jump = 1; jump <= 180; jump++)
            {
                frame++;

                if (hasLanded == false)
                {
                    verticalSpeed += GRAVITY * FRAME;
                    height = math.max(0f, height + verticalSpeed * FRAME);
                    hasLanded = height <= 0f && verticalSpeed < 0f;
                }

                Step(RunPosition(frame) + new float3(0f, height, 0f), 0f, hasLanded);

                bool leftLifted = wasLeftPlanted && _feet.IsLeftPlanted == false;
                bool rightLifted = wasRightPlanted && _feet.IsRightPlanted == false;

                if (hasLanded && (leftLifted || rightLifted))
                {
                    Assert.IsFalse(leftLifted && rightLifted, "frame " + jump + ": both feet lifted on same frame");
                    Assert.GreaterOrEqual(frame - lastLiftFrame, 4, "frame " + jump + ": takeoffs are not separated by shared half-phase");

                    lastLiftFrame = frame;
                    lifts++;
                }

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.IsTrue(hasLanded, "character did not land");
            Assert.GreaterOrEqual(lifts, 4, "gait did not recover after landing");
        }

        [Test]
        public void Strafing_StartsWithLeadingFootAndThenAlternates()
        {
            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;
            int previousSide = 0;
            int lifts = 0;

            for (int frame = 1; frame <= 180; frame++)
            {
                Step(new GroundPositionFinder().At(frame * FRAME * RUN_SPEED, 0f), 0f, true);

                bool leftLifted = wasLeftPlanted && _feet.IsLeftPlanted == false;
                bool rightLifted = wasRightPlanted && _feet.IsRightPlanted == false;

                Assert.IsFalse(leftLifted && rightLifted, "frame " + frame + ": both feet lifted at once");

                int side = leftLifted ? -1 : rightLifted ? 1 : 0;

                if (side != 0)
                {
                    if (lifts == 0)
                        Assert.AreEqual(1, side, "right foot did not start rightward motion");
                    else
                        Assert.AreNotEqual(previousSide, side, "one foot stepped twice in a row");

                    previousSide = side;
                    lifts++;
                }

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.GreaterOrEqual(lifts, 6, "too few steps in three seconds");
        }

        [Test]
        public void Strafing_PlantsLeadingFootOutwardAndPullsTrailingFootTowardMidline()
        {
            float furthestRightPlant = float.MinValue;
            float furthestLeftPlant = float.MinValue;

            Step(new GroundPositionFinder().At(0f, 0f), 0f);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;

            for (int frame = 1; frame <= 180; frame++)
            {
                float3 root = new GroundPositionFinder().At(frame * FRAME * RUN_SPEED, 0f);

                Step(root, 0f, true);

                if (wasLeftPlanted == false && _feet.IsLeftPlanted)
                    furthestLeftPlant = math.max(furthestLeftPlant, _feet.LeftFoot.x - root.x);

                if (wasRightPlanted == false && _feet.IsRightPlanted)
                    furthestRightPlant = math.max(furthestRightPlant, _feet.RightFoot.x - root.x);

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.GreaterOrEqual(
                furthestLeftPlant,
                -_body.StanceHalfWidth,
                "left foot did not return to normal stance: " + furthestLeftPlant.ToString("F3") + " m"
            );
            Assert.GreaterOrEqual(
                furthestRightPlant,
                _body.StanceHalfWidth + (_body.MaxFootSideways - _body.StanceHalfWidth) * 0.75f,
                "right foot reached only " + furthestRightPlant.ToString("F3") + " m with available reach " + _body.MaxFootSideways.ToString("F3") + " m"
            );
        }

        [Test]
        public void TurningWhileRunning_SpacesLiftoffsBySharedPhase()
        {
            float3 root = new GroundPositionFinder().At(0f, 0f);

            Step(root, 0f, true);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;
            int lastLiftFrame = -100;
            int lifts = 0;

            for (int frame = 1; frame <= 120; frame++)
            {
                float yaw = math.min(frame * 2f, 120f);
                quaternion rotation = quaternion.RotateY(math.radians(yaw));
                float3 direction = math.mul(rotation, math.forward());

                root += direction * (RUN_SPEED * FRAME);
                Step(root, yaw, true);

                bool leftLifted = wasLeftPlanted && _feet.IsLeftPlanted == false;
                bool rightLifted = wasRightPlanted && _feet.IsRightPlanted == false;

                if (leftLifted || rightLifted)
                {
                    Assert.IsFalse(leftLifted && rightLifted, "frame " + frame + ": both feet lifted at once");
                    Assert.GreaterOrEqual(frame - lastLiftFrame, 4, "frame " + frame + ": takeoffs are not separated by shared half-phase");

                    lastLiftFrame = frame;
                    lifts++;
                }

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.GreaterOrEqual(lifts, 6, "turning while moving did not produce steady gait");
        }

        [Test]
        public void PlantedFoot_SettlesOntoSteadySupport()
        {
            const float SETTLE_TOLERANCE = 0.01f;
            const float STEADY = 0.001f;
            const int SETTLE_FRAMES = 10;

            for (int x = -3; x <= 3; x++)
            {
                for (int z = 6; z <= 9; z++)
                    _world.PlaceBlock(new int3(x, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, z), BlockType.Stone);
            }

            float renderedHeight = MovementTestWorld.GROUND_HEIGHT;
            int[] steadyFrames = new int[2];
            float[] previousSupport = new float[2];
            float worst = 0f;
            string worstAt = string.Empty;

            for (int frame = 0; frame < 360; frame++)
            {
                float3 root = new GroundPositionFinder().At(0f, frame * FRAME * WALK_SPEED);

                if (_footGroundQuery.TryFindGround(_world, root + new float3(0f, 2f, 0f), 0.1f, 3f, out float ground))
                    root.y = ground;

                renderedHeight = _footMotionMath.SmoothedScalar(renderedHeight, root.y, FRAME, 0.08f);
                float3 renderedRoot = new float3(root.x, renderedHeight, root.z);

                Step(renderedRoot, 0f, true);

                for (int leg = 0; leg < 2; leg++)
                {
                    float3 foot = _feet.FootOf(leg);
                    float support = _footGroundQuery.SupportedGroundOf(_world, renderedRoot, foot, true, _settings) + ANKLE_HEIGHT;
                    bool isSteady = _feet.IsPlanted(leg) && math.abs(support - previousSupport[leg]) < STEADY;

                    steadyFrames[leg] = isSteady ? steadyFrames[leg] + 1 : 0;
                    previousSupport[leg] = support;

                    if (steadyFrames[leg] < SETTLE_FRAMES)
                        continue;

                    float gap = math.abs(foot.y - support);

                    if (gap > worst)
                        worstAt = "frame " + frame + ", leg " + leg;

                    worst = math.max(worst, gap);
                }
            }

            Assert.LessOrEqual(worst, SETTLE_TOLERANCE, "planted foot did not settle onto support: " + worst.ToString("F3") + " m, " + worstAt);
        }

        private void AssertFeetApart(string message)
        {
            float3 left = _feet.LeftFoot;
            float3 right = _feet.RightFoot;
            float apart = math.length(new float3(right.x - left.x, 0f, right.z - left.z));

            Assert.GreaterOrEqual(apart, _settings.Legs.MinFootSeparation - 0.001f, message + ": feet came together at " + apart.ToString("F3") + " m");
        }

        private void Step(float3 root, float yawDegrees)
        {
            Step(root, yawDegrees, IsGrounded(root));
        }

        private void Step(float3 root, float yawDegrees, bool isGrounded)
        {
            _feet.Update(
                root,
                quaternion.RotateY(math.radians(yawDegrees)),
                _body,
                isGrounded,
                FRAME,
                _world,
                _settings
            );
        }

        private bool IsGrounded(float3 root)
        {
            if (_footGroundQuery.TryFindGround(_world, root, 0.05f, GROUND_TOLERANCE, out float ground) == false)
                return false;

            return root.y - ground <= GROUND_TOLERANCE;
        }

        private float LongestLegFrom(float3 root)
        {
            float3 hip = root + new float3(0f, HIP_HEIGHT, 0f);

            return math.max(math.distance(hip, _feet.LeftFoot), math.distance(hip, _feet.RightFoot));
        }

        private float3 RunPosition(int frame)
        {
            return new GroundPositionFinder().At(0f, frame * FRAME * RUN_SPEED);
        }

        private GaitContacts ContactsOverSteadyGait(float speed, bool isRunning)
        {
            int warmupFrames = (int)(GAIT_WARMUP_SECONDS / FRAME);
            int frames = (int)(GAIT_SAMPLE_SECONDS / FRAME);
            GaitContacts contacts = new GaitContacts();

            for (int frame = 0; frame <= warmupFrames + frames; frame++)
            {
                _feet.UpdateRunShare(isRunning, FRAME, _settings);
                Step(new GroundPositionFinder().At(0f, frame * FRAME * speed), 0f);

                if (frame <= warmupFrames)
                    continue;

                bool isFlight = _feet.IsLeftPlanted == false && _feet.IsRightPlanted == false;
                bool isDoubleSupport = _feet.IsLeftPlanted && _feet.IsRightPlanted;

                if (isFlight)
                    contacts.FlightFrames++;

                if (isDoubleSupport)
                    contacts.DoubleSupportFrames++;
            }

            return contacts;
        }

        private void Walk(float speed, float seconds)
        {
            int frames = (int)(seconds / FRAME);

            for (int frame = 1; frame <= frames; frame++)
                Step(new GroundPositionFinder().At(0f, frame * FRAME * speed), 0f);
        }

        private void AssertWithinLegReach(float3 root, float3 foot, string message)
        {
            float distance = math.distance(root + new float3(0f, HIP_HEIGHT, 0f), foot);

            float limit = _body.LegReach + _body.MinFootSeparation * 0.5f + 0.001f;

            Assert.LessOrEqual(distance, limit, message + ": foot is " + distance.ToString("F2") + " m from pelvis");
        }

        private void AssertOutsideSolid(float3 point, string message)
        {
            int3 block = new int3(
                (int)math.floor(point.x),
                (int)math.floor(point.y),
                (int)math.floor(point.z)
            );

            Assert.IsFalse(_world.IsSolid(block), message + ": foot in block " + block);
        }

        private struct GaitContacts
        {
            public int FlightFrames;
            public int DoubleSupportFrames;
        }

        private StrideShape WalkingStride => new StrideShape(_settings.Legs.SwingShare, _settings.Legs.MaxSwingTicks * SimulationTime.TICK_DELTA, _settings.Legs.RelativeStepLength);
    }
}
