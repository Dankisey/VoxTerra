using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Creatures.Poses;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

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

        private readonly BindingFlags _methodFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly MethodInfo _setTarget;
        private readonly MethodInfo _getTarget;
        private readonly MethodInfo _clearTarget;
        private readonly List<Object> _created = new List<Object>();
        private readonly PoseComposer _composer;

        private Scene _preview;
        private Scene _activeScene;
        private int _activeRootCount;
        private bool _activeWasDirty;
        private CreatureRigView _rig;
        private Transform _neck;
        private Transform _head;
        private StaggerHeadSettings _settings;
        private StaggerHeadMotion _motion;
        private Quaternion _lookPose;
        private LookLayer _lookLayer;
        private IPoseLayer[] _layers;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public StaggerHeadMotionTests()
        {
            _setTarget = typeof(EditorSceneManager).GetMethod("SetTargetSceneForNewGameObjects", _methodFlags, null, new[] { typeof(Scene) }, null);
            _getTarget = typeof(EditorSceneManager).GetMethod("GetTargetSceneForNewGameObjects", _methodFlags);
            _clearTarget = typeof(EditorSceneManager).GetMethod("ClearTargetSceneForNewGameObjects", _methodFlags);
            _composer = new PoseComposer(boneBlenderDependency: _testComposition.Get<BoneBlender>());
        }

        [SetUp]
        public void SetUp()
        {
            Assert.NotNull(_setTarget);
            Assert.NotNull(_getTarget);
            Assert.NotNull(_clearTarget);
            _activeScene = SceneManager.GetActiveScene();
            _activeRootCount = _activeScene.rootCount;
            _activeWasDirty = _activeScene.isDirty;
            _preview = EditorSceneManager.NewPreviewScene();
            GameObject root = CreateObject("StaggerHeadTestRig");
            _neck = CreateObject("Neck").transform;
            _neck.SetParent(root.transform, false);
            _neck.localRotation = Quaternion.Euler(20f, 35f, 10f);
            _head = CreateObject("Head").transform;
            _head.SetParent(_neck, false);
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
            _rig = _testComposition.AddComponent<CreatureRigView>(root);
            _rig.Bind(definition);
            _settings = new StaggerHeadSettings();
            _motion = new StaggerHeadMotion();
            _lookPose = Quaternion.Euler(12f, 25f, -8f);
            _head.localRotation = _lookPose;
            _lookLayer = new LookLayer(_lookPose);
            _layers = new IPoseLayer[] { _lookLayer, new CreatureStaggerHeadLayer(_motion) };
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = _created.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(_created[index]);

            _created.Clear();
            EditorSceneManager.ClosePreviewScene(_preview);
            Assert.AreEqual(_activeScene, SceneManager.GetActiveScene());
            Assert.AreEqual(_activeRootCount, _activeScene.rootCount);
            Assert.AreEqual(_activeWasDirty, _activeScene.isDirty);
        }

        [Test]
        public void NeutralHeadMotion_LeavesTheOrdinaryLookPoseUntouched()
        {
            _motion.Advance(false, FRAME_SECONDS, _settings);
            Compose();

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
                _motion.Advance(true, entryStep, _settings);
                Compose();

                Assert.That(_motion.Weight, Is.GreaterThan(previousWeight));

                if (step == 0)
                    Assert.That(_motion.Weight, Is.LessThan(1f));

                previousWeight = _motion.Weight;
            }

            Assert.That(_motion.Weight, Is.EqualTo(1f).Within(WEIGHT_TOLERANCE));
            float releaseStep = _settings.FadeOutSeconds / FADE_STEPS;

            for (int step = 0; step < FADE_STEPS; step++)
            {
                _motion.Advance(false, releaseStep, _settings);
                Compose();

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
        public void ComposedHead_DoesNotAccumulateTheSwayAcrossFramesWithRotatedBoneRests()
        {
            _motion.Advance(true, _settings.FadeInSeconds, _settings);
            Compose();
            Quaternion firstPose = _head.localRotation;
            Assert.That(Quaternion.Angle(firstPose, _lookPose), Is.GreaterThan(ANGLE_TOLERANCE));

            for (int frame = 0; frame < REPEATED_FRAMES; frame++)
            {
                Compose();
                Assert.That(Quaternion.Angle(_head.localRotation, firstPose), Is.LessThan(ANGLE_TOLERANCE));
            }
        }

        [Test]
        public void HeadMotion_PreservesNewLookPosesInsteadOfReplacingThemWithRest()
        {
            _motion.Advance(true, _settings.FadeInSeconds, _settings);
            Compose();
            Quaternion newLook = Quaternion.Euler(-15f, -30f, 9f);
            _lookLayer.Rotation = newLook;

            Compose();
            Assert.That(Quaternion.Angle(_head.localRotation, newLook), Is.GreaterThan(ANGLE_TOLERANCE));
            _motion.Reset();
            Compose();

            Assert.That(Quaternion.Angle(_head.localRotation, newLook), Is.LessThan(ANGLE_TOLERANCE));
        }

        [Test]
        public void Reset_StopsTheMotionWithoutChangingTheFrozenPoseUntilComposition()
        {
            _motion.Advance(true, _settings.FadeInSeconds, _settings);
            Compose();
            Quaternion frozenHead = _head.localRotation;
            Quaternion frozenNeck = Quaternion.Euler(-11f, 24f, 9f);
            _neck.localRotation = frozenNeck;
            Vector3 frozenHeadPosition = _head.localPosition;

            _motion.Reset();

            Assert.That(_motion.Weight, Is.EqualTo(0f));
            Assert.That(_motion.PitchDegrees, Is.EqualTo(0f));
            Assert.That(_motion.RollDegrees, Is.EqualTo(0f));
            Assert.IsFalse(_motion.TryGetTurn(_rig, out Quaternion clearedTurn));
            Assert.That(Quaternion.Angle(clearedTurn, Quaternion.identity), Is.LessThan(ANGLE_TOLERANCE));
            Assert.That(Quaternion.Angle(_head.localRotation, frozenHead), Is.LessThan(ANGLE_TOLERANCE));
            Assert.AreEqual(frozenHeadPosition, _head.localPosition);
            Assert.That(Quaternion.Angle(_neck.localRotation, frozenNeck), Is.LessThan(ANGLE_TOLERANCE));

            PoseFrame frame = Frame();
            _composer.ComposeSingleBone(CreatureBone.Head, _layers, frame);

            Assert.That(Quaternion.Angle(_head.localRotation, _lookPose), Is.LessThan(ANGLE_TOLERANCE));
            Assert.That(Quaternion.Angle(_neck.localRotation, frozenNeck), Is.LessThan(ANGLE_TOLERANCE));
        }

        [Test]
        public void MissingHead_ProducesNoTargetAndCanResetItsClocks()
        {
            CreatureRigView headless = _testComposition.AddComponent<CreatureRigView>(CreateObject("HeadlessRig"));
            _motion.Advance(true, FRAME_SECONDS, _settings);

            Assert.IsFalse(_motion.TryGetTurn(headless, out Quaternion turn));
            Assert.That(Quaternion.Angle(turn, Quaternion.identity), Is.LessThan(ANGLE_TOLERANCE));
            Assert.DoesNotThrow(() => _motion.Reset());
            Assert.That(_motion.Weight, Is.EqualTo(0f));
        }

        [Test]
        public void Queries_LeaveTheComposedBonesAndMotionClocksUntouched()
        {
            _motion.Advance(true, _settings.FadeInSeconds, _settings);
            Compose();
            Assert.IsTrue(_motion.TryGetTurn(_rig, out Quaternion firstTurn));
            Quaternion headBefore = _head.localRotation;
            Quaternion neckBefore = _neck.localRotation;
            Vector3 pointBefore = _head.position;
            float weightBefore = _motion.Weight;
            float pitchBefore = _motion.PitchDegrees;
            float rollBefore = _motion.RollDegrees;

            for (int query = 0; query < REPEATED_FRAMES; query++)
            {
                Assert.IsTrue(_motion.TryGetTurn(_rig, out Quaternion turn));
                Assert.That(Quaternion.Angle(firstTurn, turn), Is.LessThan(ANGLE_TOLERANCE));
            }

            Assert.AreEqual(weightBefore, _motion.Weight);
            Assert.AreEqual(pitchBefore, _motion.PitchDegrees);
            Assert.AreEqual(rollBefore, _motion.RollDegrees);
            Assert.AreEqual(pointBefore, _head.position);
            Assert.That(Quaternion.Angle(headBefore, _head.localRotation), Is.LessThan(ANGLE_TOLERANCE));
            Assert.That(Quaternion.Angle(neckBefore, _neck.localRotation), Is.LessThan(ANGLE_TOLERANCE));
        }

        [Test]
        public void Sway_TiltsInTheBodyAxesWhenTheRigAndBoneRestsAreRotated()
        {
            const float BODY_YAW = 73f;
            _rig.transform.rotation = Quaternion.Euler(0f, BODY_YAW, 0f);
            _lookLayer.Rotation = _rig.RestLocalRotationOf(CreatureBone.Head);
            _motion.Advance(true, _settings.FadeInSeconds, _settings);
            Quaternion tilt = Quaternion.Euler(_motion.PitchDegrees, 0f, _motion.RollDegrees);
            Quaternion expected = _rig.transform.rotation * tilt * _rig.RestRotationOf(CreatureBone.Head);

            Compose();

            Assert.That(Quaternion.Angle(expected, _head.rotation), Is.LessThan(ANGLE_TOLERANCE));
        }

        [Test]
        public void Reset_RestartsTheFadeAndCycleFromTheSameStateAsANewMotion()
        {
            _motion.Advance(true, _settings.CycleSeconds, _settings);
            _motion.Advance(false, _settings.FadeOutSeconds * 0.5f, _settings);
            _motion.Reset();
            StaggerHeadMotion fresh = new StaggerHeadMotion();
            float stepSeconds = _settings.FadeInSeconds / FADE_STEPS;

            for (int step = 0; step < FADE_STEPS; step++)
            {
                _motion.Advance(true, stepSeconds, _settings);
                fresh.Advance(true, stepSeconds, _settings);

                Assert.AreEqual(fresh.Weight, _motion.Weight);
                Assert.AreEqual(fresh.PitchDegrees, _motion.PitchDegrees);
                Assert.AreEqual(fresh.RollDegrees, _motion.RollDegrees);
            }
        }

        private Vector2 NormalizedTilt()
        {
            return new Vector2(_motion.PitchDegrees / _settings.PitchDegrees, _motion.RollDegrees / _settings.RollDegrees);
        }

        private GameObject CreateObject(string name)
        {
            Scene previous = (Scene)_getTarget.Invoke(null, null);

            try
            {
                _setTarget.Invoke(null, new object[] { _preview });
                GameObject instance = new GameObject(name);
                _created.Add(instance);
                Assert.AreEqual(_preview, instance.scene);

                return instance;
            }
            finally
            {
                bool hasOtherTarget = previous != SceneManager.GetActiveScene() && previous.IsValid() && previous.isLoaded;

                if (hasOtherTarget)
                    _setTarget.Invoke(null, new object[] { previous });
                else
                    _clearTarget.Invoke(null, null);
            }
        }

        private void Compose()
        {
            PoseFrame frame = Frame();
            _composer.Compose(_layers, frame);
        }

        private PoseFrame Frame()
        {
            PoseClock clock = new PoseClock(0u, 0f, 0f, 0f);

            return new PoseFrame(_rig, null, clock, movementStepDependency: _testComposition.Get<MovementStep>());
        }

        private sealed class LookLayer : IPoseLayer
        {
            public LookLayer(Quaternion rotation)
            {
                Rotation = rotation;
            }

            public PoseLayerKind Kind => PoseLayerKind.Strike;

            public Quaternion Rotation { get; set; }

            public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
            {
                target = default(BoneTarget);

                if (bone != CreatureBone.Head)
                    return false;

                target = new BoneTarget(UnityEngine.Vector3.zero, false, Rotation, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true);

                return true;
            }
        }
    }
}
