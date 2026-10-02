using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class StaggerHeadMotionTests
    {
        private const byte RIG_ID = 1;
        private const float FRAME_SECONDS = 1f / 60f;
        private const float ANGLE_TOLERANCE = 0.05f;
        private const float WEIGHT_TOLERANCE = 0.0001f;
        private const int FADE_STEPS = 8;
        private const int REPEATED_FRAMES = 120;
        private const int SWAY_FRAMES = 240;

        private readonly List<Object> _created = new List<Object>();

        private CreatureRigView _rig;
        private Transform _head;
        private StaggerHeadSettings _settings;
        private StaggerHeadMotion _motion;
        private Quaternion _lookPose;

        [SetUp]
        public void SetUp()
        {
            GameObject root = CreateObject("StaggerHeadTestRig");
            Transform neck = CreateObject("Neck").transform;
            neck.SetParent(root.transform, false);
            neck.localRotation = Quaternion.Euler(20f, 35f, 10f);
            _head = CreateObject("Head").transform;
            _head.SetParent(neck, false);
            _head.localRotation = Quaternion.Euler(60f, 0f, 25f);
            CreatureRigDefinition definition = ScriptableObject.CreateInstance<CreatureRigDefinition>();
            _created.Add(definition);
            definition.ApplyForAuthoring(
                RIG_ID,
                "Stagger head test",
                CreatureBone.Neck,
                new[]
                {
                    new CreatureRigSlot(CreatureBone.Neck, "Neck"),
                    new CreatureRigSlot(CreatureBone.Head, "Head")
                },
                new CreatureLimb[0]
            );
            _rig = root.AddComponent<CreatureRigView>();
            _rig.Bind(definition);
            _settings = new StaggerHeadSettings();
            _motion = new StaggerHeadMotion();
            _lookPose = Quaternion.Euler(12f, 25f, -8f);
            _head.localRotation = _lookPose;
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = _created.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(_created[index]);

            _created.Clear();
        }

        [Test]
        public void NeutralHeadMotion_LeavesTheOrdinaryLookPoseUntouched()
        {
            _motion.Advance(false, FRAME_SECONDS, _settings);
            _motion.Apply(_rig);

            Assert.That(_motion.Weight, Is.EqualTo(0f));
            Assert.That(_motion.PitchDegrees, Is.EqualTo(0f));
            Assert.That(_motion.RollDegrees, Is.EqualTo(0f));
            Assert.That(Quaternion.Angle(_head.localRotation, _lookPose), Is.LessThan(ANGLE_TOLERANCE));
        }

        [Test]
        public void HeadMotion_EntersAndReleasesSmoothlyThenReturnsExactlyToTheOrdinaryPose()
        {
            float previousWeight = 0f;
            float entryStep = _settings.FadeInSeconds / FADE_STEPS;

            for (int step = 0; step < FADE_STEPS; step++)
            {
                _motion.RestoreHead(_rig);
                _motion.Advance(true, entryStep, _settings);
                _motion.Apply(_rig);

                Assert.That(_motion.Weight, Is.GreaterThan(previousWeight));

                if (step == 0)
                    Assert.That(_motion.Weight, Is.LessThan(1f));

                previousWeight = _motion.Weight;
            }

            Assert.That(_motion.Weight, Is.EqualTo(1f).Within(WEIGHT_TOLERANCE));
            float releaseStep = _settings.FadeOutSeconds / FADE_STEPS;

            for (int step = 0; step < FADE_STEPS; step++)
            {
                _motion.RestoreHead(_rig);
                _motion.Advance(false, releaseStep, _settings);
                _motion.Apply(_rig);

                Assert.That(_motion.Weight, Is.LessThan(previousWeight));

                if (step == 0)
                    Assert.That(_motion.Weight, Is.GreaterThan(0f));

                previousWeight = _motion.Weight;
            }

            Assert.That(_motion.Weight, Is.EqualTo(0f));
            Assert.That(_motion.PitchDegrees, Is.EqualTo(0f));
            Assert.That(_motion.RollDegrees, Is.EqualTo(0f));
            Assert.That(Quaternion.Angle(_head.localRotation, _lookPose), Is.LessThan(ANGLE_TOLERANCE));
        }

        [Test]
        public void Sway_StaysWithinItsSmallAngleLimitsAndMovesToBothSides()
        {
            bool hasPositiveRoll = false;
            bool hasNegativeRoll = false;

            for (int frame = 0; frame < SWAY_FRAMES; frame++)
            {
                _motion.Advance(true, FRAME_SECONDS, _settings);

                Assert.That(Mathf.Abs(_motion.PitchDegrees), Is.LessThanOrEqualTo(_settings.PitchDegrees));
                Assert.That(Mathf.Abs(_motion.RollDegrees), Is.LessThanOrEqualTo(_settings.RollDegrees));
                Assert.That(_motion.Weight, Is.InRange(0f, 1f));
                hasPositiveRoll |= _motion.RollDegrees > 0f;
                hasNegativeRoll |= _motion.RollDegrees < 0f;
            }

            Assert.That(hasPositiveRoll, Is.True);
            Assert.That(hasNegativeRoll, Is.True);
        }

        [Test]
        public void HeadMotion_FollowsOneSmoothCircleThroughAllFourQuadrants()
        {
            const int CYCLE_STEPS = 64;
            const float FULL_TURN = 360f;
            const float MAXIMUM_STEP = 10f;
            const float MINIMUM_RADIUS = 0.98f;
            const float MAXIMUM_RADIUS = 1.02f;
            const float TURN_TOLERANCE = 0.1f;
            const float DEFAULT_TILT_DEGREES = 7f;
            const float DEFAULT_CYCLE_SECONDS = 1.2f;
            Assert.That(_settings.PitchDegrees, Is.EqualTo(DEFAULT_TILT_DEGREES));
            Assert.That(_settings.RollDegrees, Is.EqualTo(DEFAULT_TILT_DEGREES));
            Assert.That(_settings.CycleSeconds, Is.EqualTo(DEFAULT_CYCLE_SECONDS));
            _motion.Advance(true, _settings.FadeInSeconds, _settings);
            Vector2 previousTilt = NormalizedTilt();
            bool[] visitedQuadrants = new bool[4];
            float accumulatedTurn = 0f;
            float cycleStep = _settings.CycleSeconds / CYCLE_STEPS;

            for (int step = 0; step < CYCLE_STEPS; step++)
            {
                _motion.Advance(true, cycleStep, _settings);
                Vector2 tilt = NormalizedTilt();
                float turn = Vector2.SignedAngle(previousTilt, tilt);
                int quadrant = (tilt.x >= 0f ? 0 : 1) + (tilt.y >= 0f ? 0 : 2);

                Assert.That(_motion.Weight, Is.EqualTo(1f).Within(WEIGHT_TOLERANCE));
                Assert.That(tilt.magnitude, Is.InRange(MINIMUM_RADIUS, MAXIMUM_RADIUS));
                Assert.That(turn, Is.GreaterThan(0f).And.LessThan(MAXIMUM_STEP));
                visitedQuadrants[quadrant] = true;
                accumulatedTurn += turn;
                previousTilt = tilt;
            }

            Assert.That(visitedQuadrants, Is.All.True);
            Assert.That(accumulatedTurn, Is.EqualTo(FULL_TURN).Within(TURN_TOLERANCE));
        }

        [Test]
        public void RestoredHead_DoesNotAccumulateTheSwayAcrossFramesWithRotatedBoneRests()
        {
            _motion.Advance(true, _settings.FadeInSeconds, _settings);
            _motion.Apply(_rig);
            Quaternion firstPose = _head.localRotation;
            Assert.That(Quaternion.Angle(firstPose, _lookPose), Is.GreaterThan(ANGLE_TOLERANCE));

            for (int frame = 0; frame < REPEATED_FRAMES; frame++)
            {
                _motion.RestoreHead(_rig);
                Assert.That(Quaternion.Angle(_head.localRotation, _lookPose), Is.LessThan(ANGLE_TOLERANCE));
                _motion.Apply(_rig);
                Assert.That(Quaternion.Angle(_head.localRotation, firstPose), Is.LessThan(ANGLE_TOLERANCE));
            }
        }

        [Test]
        public void HeadMotion_PreservesNewLookPosesInsteadOfReplacingThemWithRest()
        {
            _motion.Advance(true, _settings.FadeInSeconds, _settings);
            _motion.Apply(_rig);
            _motion.RestoreHead(_rig);
            Quaternion newLook = Quaternion.Euler(-15f, -30f, 9f);
            _head.localRotation = newLook;

            _motion.Apply(_rig);
            Assert.That(Quaternion.Angle(_head.localRotation, newLook), Is.GreaterThan(ANGLE_TOLERANCE));
            _motion.RestoreHead(_rig);

            Assert.That(Quaternion.Angle(_head.localRotation, newLook), Is.LessThan(ANGLE_TOLERANCE));
        }

        [Test]
        public void ResetOnDeath_RemovesTheAppliedTurnAndStopsTheMotionImmediately()
        {
            _motion.Advance(true, _settings.FadeInSeconds, _settings);
            _motion.Apply(_rig);

            _motion.Reset(_rig);
            _motion.Advance(false, FRAME_SECONDS, _settings);
            _motion.Apply(_rig);

            Assert.That(_motion.Weight, Is.EqualTo(0f));
            Assert.That(_motion.PitchDegrees, Is.EqualTo(0f));
            Assert.That(_motion.RollDegrees, Is.EqualTo(0f));
            Assert.That(Quaternion.Angle(_head.localRotation, _lookPose), Is.LessThan(ANGLE_TOLERANCE));
        }

        [Test]
        public void MissingHead_DoesNotBreakApplyRestoreOrReset()
        {
            CreatureRigView headless = CreateObject("HeadlessRig").AddComponent<CreatureRigView>();
            _motion.Advance(true, FRAME_SECONDS, _settings);

            Assert.DoesNotThrow(() => _motion.Apply(headless));
            Assert.DoesNotThrow(() => _motion.RestoreHead(headless));
            Assert.DoesNotThrow(() => _motion.Reset(headless));
            Assert.That(_motion.Weight, Is.EqualTo(0f));
        }

        private Vector2 NormalizedTilt()
        {
            return new Vector2(_motion.PitchDegrees / _settings.PitchDegrees, _motion.RollDegrees / _settings.RollDegrees);
        }

        private GameObject CreateObject(string name)
        {
            GameObject instance = new GameObject(name);
            _created.Add(instance);

            return instance;
        }
    }
}
