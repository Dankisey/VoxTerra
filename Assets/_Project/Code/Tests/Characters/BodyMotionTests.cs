using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class BodyMotionTests
    {
        private const float FRAME = 1f / 60f;
        private const float SCALE = 1f;
        private const float RUN_SPEED = 6f;
        private const float RUNNING = 1f;
        private const float WALKING_SPEED = 4f;
        private const int SETTLE_FRAMES = 60;
        private const float WALKING = 0f;

        // The held gait phase still bobs the body by a fixed amount, which the sway smoothing reaches over these frames.
        private const int SWAY_SETTLE_FRAMES = 60;
        private const float ANKLE_HEIGHT = 0.125f;
        private const float HIP_HEIGHT = 0.5f;
        private const float SHOULDER_HEIGHT = 1.125f;
        private const float SHOULDER_HALF_WIDTH = 0.15625f;
        private const float ARM_REST_LENGTH = 0.5f;

        private CharacterAnimationSettings _settings;
        private CharacterProportions _proportions;
        private BodyMotion _body;
        private readonly ArmReachLimiter _armReachLimiter;
        private readonly CharacterAnimationSettingsFactory _characterAnimationSettingsFactory;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly DodgePose _dodgePose;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public BodyMotionTests()
        {
            _armReachLimiter = _testComposition.Get<ArmReachLimiter>();
            _characterAnimationSettingsFactory = _testComposition.Get<CharacterAnimationSettingsFactory>();
            _characterProportionCalculator = _testComposition.Get<CharacterProportionCalculator>();
            _dodgePose = _testComposition.Get<DodgePose>();
        }

        [SetUp]
        public void SetUp()
        {
            _settings = _characterAnimationSettingsFactory.CreateDefault();
            _body = new BodyMotion(
                armReachLimiterDependency: _armReachLimiter,
                dodgePoseDependency: _dodgePose,
                footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                movementStepDependency: _testComposition.Get<MovementStep>()
            );
            _proportions = _characterProportionCalculator.From(
                SCALE,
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
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void Standing_KeepsHandsBesideTheBody()
        {
            Step(float3.zero, float3.zero, 0f, false);

            Assert.AreEqual(-_settings.Arms.HandClearance, _body.LeftHand.x, 0.001f);
            Assert.AreEqual(_settings.Arms.HandClearance, _body.RightHand.x, 0.001f);
            Assert.Less(_body.LeftHand.y, SHOULDER_HEIGHT, "hand rose above shoulder");
            Assert.Greater(_body.LeftHand.y, HIP_HEIGHT, "hand fell below pelvis");
        }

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

                Assert.LessOrEqual(localLeft.x, -_settings.Arms.HandClearance + 0.001f, "left, frame " + frame);
                Assert.GreaterOrEqual(localRight.x, _settings.Arms.HandClearance - 0.001f, "right, frame " + frame);
            }
        }

        [Test]
        public void HandSwing_RaisesTheHandAtTheEndsOfTheArc()
        {
            float3 velocity = new float3(0f, 0f, RUN_SPEED);
            float lowestAtRest = float.MaxValue;
            float highestAtSwing = float.MinValue;

            // Skip acceleration lean so this measures only the arm swing arc.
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

            Assert.Greater(highestAtSwing, lowestAtRest + 0.01f, "hand did not rise during swing; no arc");
        }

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

                Assert.LessOrEqual(localLeft.x, -_settings.Arms.HandClearance + 0.001f, "left, frame " + frame);
                Assert.GreaterOrEqual(localRight.x, _settings.Arms.HandClearance - 0.001f, "right, frame " + frame);
            }
        }

        [TestCase(WALKING_SPEED)]
        [TestCase(RUN_SPEED)]
        public void LeftLegForward_SwingsTheLeftHandBack(float speed)
        {
            float3 velocity = new float3(0f, 0f, speed);
            float leftLegLandingPhase = _settings.Legs.SwingShare;

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
                Step(velocity, float3.zero, leftLegLandingPhase, false);

            Assert.Less(_body.LeftHand.z, _body.RightHand.z, "the left hand swings with the left leg, like a pacing camel");
        }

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

            Assert.IsTrue(sawLeftAhead, "left hand never moved ahead of right");
            Assert.IsTrue(sawRightAhead, "right hand never moved ahead of left");
        }

        [Test]
        public void HandSwing_GrowsWithSpeed()
        {
            float standing = ForwardHandSwingRangeAt(0f);
            float walking = ForwardHandSwingRangeAt(2f);
            float running = ForwardHandSwingRangeAt(RUN_SPEED);

            Assert.Less(standing, 0.01f, "arms swing while standing");
            Assert.Greater(walking, standing);
            Assert.Greater(running, walking);
        }

        [Test]
        public void Acceleration_LeansTheBodyForward()
        {
            for (int frame = 1; frame <= 20; frame++)
                Step(new float3(0f, 0f, frame * 0.4f), PositionAt(frame), 0f, false);

            Assert.Greater(_body.Lean, 0f, "acceleration did not lean body forward");

            for (int frame = 21; frame <= 60; frame++)
                Step(new float3(0f, 0f, math.max(0f, 8f - (frame - 20) * 0.4f)), PositionAt(frame), 0f, false);

            Assert.Less(_body.Lean, 0f, "braking did not lean body back");
        }

        [Test]
        public void SteadySpeed_LeansTheBodyForward()
        {
            for (int frame = 1; frame <= 120; frame++)
                Step(new float3(0f, 0f, RUN_SPEED), PositionAt(frame), 0f, false);

            Assert.AreEqual(_settings.Body.RunLeanDegrees, math.degrees(_body.Lean), 0.5f);
        }

        [Test]
        public void Landing_CrouchesByFallSpeed()
        {
            float3 falling = new float3(0f, -10f, 0f);

            for (int frame = 1; frame <= 10; frame++)
                Step(falling, float3.zero, 0f, true);

            Step(float3.zero, float3.zero, 0f, false);

            float crouch = _body.HipDrop;

            Assert.Greater(crouch, 0.05f, "landing did not crouch");
            Assert.LessOrEqual(crouch, _settings.Body.MaxCrouch + 0.0001f, "crouch exceeds limit");

            for (int frame = 1; frame <= 60; frame++)
                Step(float3.zero, float3.zero, 0f, false);

            Assert.Less(_body.HipDrop, 0.001f, "crouch did not recover");
        }

        [Test]
        public void SoftLanding_CrouchesLessThanHardOne()
        {
            float soft = CrouchAfterFall(-3f);

            _body = new BodyMotion(
                armReachLimiterDependency: _armReachLimiter,
                dodgePoseDependency: _dodgePose,
                footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                movementStepDependency: _testComposition.Get<MovementStep>()
            );

            float hard = CrouchAfterFall(-20f);

            Assert.Less(soft, hard);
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
                    float3.zero,
                    0f,
                    WALKING,
                    false,
                    _proportions,
                    FRAME,
                    _settings,
                    isDodging: true,
                    dodgeYaw: 0f
                );
            }

            Assert.That(_body.Lean, Is.GreaterThan(0f));
            Assert.That(_body.LeftHand.z, Is.LessThan(-0.01f));
            Assert.That(_body.RightHand.z, Is.LessThan(-0.01f));
        }

        [Test]
        public void DodgePose_TrailsFeetWithoutChangingTheirHeight()
        {
            float3 foot = new float3(0.2f, 0.1f, 0.6f);

            float3 trailed = _dodgePose.TrailingFoot(foot, 0f, 1f, 0.2f);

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

        private float ForwardHandSwingRangeAt(float speed)
        {
            BodyMotion motion = new BodyMotion(
                armReachLimiterDependency: _armReachLimiter,
                dodgePoseDependency: _dodgePose,
                footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                movementStepDependency: _testComposition.Get<MovementStep>()
            );
            float3 velocity = new float3(0f, 0f, speed);
            float lowest = float.MaxValue;
            float highest = float.MinValue;

            for (int frame = 1; frame <= 60; frame++)
            {
                float phase = frame * FRAME / 0.625f % 1f;

                motion.Update(float3.zero, quaternion.identity, float2.zero, false, velocity, phase, RunShareAt(velocity), false, _proportions, FRAME, _settings);

                lowest = math.min(lowest, motion.LeftHand.z);
                highest = math.max(highest, motion.LeftHand.z);
            }

            return highest - lowest;
        }

        private float3 PositionAt(int frame)
        {
            return new float3(0f, 0f, frame * FRAME * RUN_SPEED);
        }

        [Test]
        public void ConsecutiveTakeoffs_RollTheBodyToOppositeSides()
        {
            float first = RollDuringJump(new float3(0f, 0f, RUN_SPEED));
            float second = RollDuringJump(new float3(0f, 0f, RUN_SPEED));

            Assert.AreNotEqual(0f, first, "first takeoff produced no roll");
            Assert.Less(first * second, 0f, "successive takeoffs rolled body to the same side");
        }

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

                Assert.AreEqual(sign, math.sign(_body.Roll), "frame " + frame + ": roll reversed in air");
                Assert.Greater(math.abs(_body.Roll), 0.02f, "frame " + frame + ": roll faded in air");
            }
        }

        [Test]
        public void StandingJump_DoesNotRollTheBody()
        {
            Assert.AreEqual(0f, RollDuringJump(float3.zero), 0.001f, "standing jump tilted body");
        }

        [Test]
        public void ArmLongerThanTheReach_IsShortenedKeepingItsDirection()
        {
            float3 stretched = new float3(0.6f, -0.4f, 0.5f);

            float3 limited = _armReachLimiter.WithinArmReach(stretched, _proportions);

            Assert.AreEqual(_proportions.ArmReach, math.length(limited), 0.0001f, "arm was not limited to its length");
            Assert.AreEqual(
                1f,
                math.dot(math.normalize(stretched), math.normalize(limited)),
                0.0001f,
                "limiting changed hand direction"
            );
        }

        [Test]
        public void ArmWithinTheReach_RemainsUntouched()
        {
            float3 bent = new float3(0.1f, -0.2f, 0.05f);

            Assert.AreEqual(bent, _armReachLimiter.WithinArmReach(bent, _proportions));
        }

        [Test]
        public void Standing_BreathesAndMovingDoesNot()
        {
            Assert.Greater(HipTravelOver(float3.zero, 120), 0.001f, "pelvis does not move at rest");

            _body = new BodyMotion(
                armReachLimiterDependency: _armReachLimiter,
                dodgePoseDependency: _dodgePose,
                footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                movementStepDependency: _testComposition.Get<MovementStep>()
            );

            float3 velocity = new float3(0f, 0f, RUN_SPEED);

            Assert.AreEqual(0f, HipTravelOverBreathOnly(velocity, 120), 0.0001f, "breathing was not suppressed while moving");
        }

        [Test]
        public void Airborne_RaisesAndSpreadsTheHands()
        {
            for (int frame = 0; frame < 60; frame++)
                Step(float3.zero, float3.zero, 0f, false);

            float groundedHeight = _body.LeftHand.y;
            float groundedSide = math.abs(_body.LeftHand.x);

            for (int frame = 0; frame < 60; frame++)
                Step(new float3(0f, -2f, 0f), float3.zero, 0f, true);

            Assert.Greater(_body.LeftHand.y, groundedHeight + 0.02f, "hand did not rise in air");
            Assert.Greater(math.abs(_body.LeftHand.x), groundedSide + 0.02f, "hand did not spread wider in air");
        }

        private float RollDuringJump(float3 velocity)
        {
            for (int frame = 0; frame < 30; frame++)
                Step(velocity, float3.zero, frame * 0.05f, false);

            for (int frame = 0; frame < 30; frame++)
                Step(velocity, float3.zero, (30 + frame) * 0.05f, true);

            return _body.Roll;
        }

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
                    RunShareAt(velocity),
                    false,
                    _proportions,
                    FRAME,
                    _settings
                );

                bool hasSettled = frame >= SWAY_SETTLE_FRAMES;

                if (hasSettled == false)
                    continue;

                lowest = math.min(lowest, _body.HipDrop);
                highest = math.max(highest, _body.HipDrop);
            }

            return highest - lowest;
        }

        // These tests treat the run speed as running and every slower speed as walking.
        private float RunShareAt(float3 velocity)
        {
            float speed = math.length(new float2(velocity.x, velocity.z));

            return speed >= RUN_SPEED ? RUNNING : WALKING;
        }

        private void Step(float3 velocity, float3 root, float gaitPhase, bool isAirborne)
        {
            _body.Update(root, quaternion.identity, float2.zero, false, velocity, gaitPhase, RunShareAt(velocity), isAirborne, _proportions, FRAME, _settings);
        }

        private float HeadYawAfterLooking(float lookYaw, float bodyYaw, bool isCombatMode, int frames)
        {
            LookFor(new float2(lookYaw, 0f), bodyYaw, isCombatMode, frames);

            return _body.HeadYaw;
        }

        private float HeadPitchAfterLooking(float lookPitch, bool isCombatMode, int frames)
        {
            LookFor(new float2(0f, lookPitch), 0f, isCombatMode, frames);

            return _body.HeadPitch;
        }

        private void LookFor(float2 look, float bodyYaw, bool isCombatMode, int frames)
        {
            quaternion rotation = quaternion.RotateY(bodyYaw);

            for (int frame = 1; frame <= frames; frame++)
                _body.Update(float3.zero, rotation, look, isCombatMode, float3.zero, 0f, WALKING, false, _proportions, FRAME, _settings);
        }
    }
}
