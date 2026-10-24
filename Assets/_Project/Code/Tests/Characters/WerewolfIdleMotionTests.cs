using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Creatures.Poses;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class WerewolfIdleMotionTests
    {
        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Werewolf/Werewolf.asset";
        private const float FRAME = 1f / 60f;
        private const int SETTLE_FRAMES = 120;
        private const int OBSERVE_FRAMES = 600;
        private const int RELEASE_FRAMES = 30;
        private const float POSITION_TOLERANCE = 0.0002f;
        private const float ANGLE_TOLERANCE = 0.1f;
        private const float RUN_SPEED = 5f;
        private const int FADE_STEPS = 8;
        private const float BODY_YAW = 73f;
        private const float QUARTER_CYCLE = 0.25f;
        private const float HALF_CYCLE = 0.5f;

        private readonly BindingFlags _methodFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly MethodInfo _setTarget;
        private readonly MethodInfo _getTarget;
        private readonly MethodInfo _clearTarget;
        private readonly List<GameObject> _created = new List<GameObject>();
        private readonly List<CreatureBody> _bodies = new List<CreatureBody>();
        private readonly PoseComposer _composer;

        private Scene _preview;
        private Scene _activeScene;
        private int _activeRootCount;
        private bool _activeWasDirty;
        private CreatureSpecies _species;
        private GameObjectFactory _objects;
        private MovementTestWorld _world;
        private readonly CreaturePoser _creaturePoser;
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public WerewolfIdleMotionTests()
        {
            _setTarget = typeof(EditorSceneManager).GetMethod("SetTargetSceneForNewGameObjects", _methodFlags, null, new[] { typeof(Scene) }, null);
            _getTarget = typeof(EditorSceneManager).GetMethod("GetTargetSceneForNewGameObjects", _methodFlags);
            _clearTarget = typeof(EditorSceneManager).GetMethod("ClearTargetSceneForNewGameObjects", _methodFlags);
            _composer = new PoseComposer(boneBlenderDependency: _testComposition.Get<BoneBlender>());
            _creaturePoser = _testComposition.Get<CreaturePoser>();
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
            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            _species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);
            _world = new MovementTestWorld();

            Assert.IsNotNull(_species, SPECIES_PATH);
            Assert.IsTrue(_species.Idle.IsEnabled, "idle must be enabled in werewolf asset");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (CreatureBody body in _bodies)
                body.Destroy();

            _bodies.Clear();

            foreach (GameObject created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
            _objects.Dispose();
            _world.Dispose();
            EditorSceneManager.ClosePreviewScene(_preview);
            Assert.AreEqual(_activeScene, SceneManager.GetActiveScene());
            Assert.AreEqual(_activeRootCount, _activeScene.rootCount);
            Assert.AreEqual(_activeWasDirty, _activeScene.isDirty);
        }

        [Test]
        public void Species_KeepsIdleSmallAndSlowerThanTheGait()
        {
            CreatureIdleAnimationSettings settings = _species.Idle;

            Assert.That(settings.BreathHeight, Is.InRange(0.005f, 0.04f));
            Assert.That(settings.WeightShiftDistance, Is.InRange(0.01f, 0.06f));
            Assert.That(settings.HeadYawDegrees, Is.InRange(2f, 12f));
            Assert.That(settings.TailYawDegrees, Is.InRange(2f, 12f));
            Assert.Greater(settings.WeightShiftSeconds, _species.BreathSeconds);
            Assert.Greater(settings.HeadLookSeconds, settings.WeightShiftSeconds);
            Assert.Less(settings.FadeOutSeconds, settings.FadeInSeconds);
        }

        [Test]
        public void Standing_MovesBodyHeadAndTailWithoutSlidingPlantedFeet()
        {
            CreatureBody body = Assemble();

            PoseFrames(body, SETTLE_FRAMES);

            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            Transform head = body.Rig.BoneOf(CreatureBone.Head);
            Transform tail = body.Rig.BoneOf(CreatureBone.Tail);
            Vector3[] plantedFeet = FootPositionsOf(body);
            Vector3 rootPosition = body.Root.transform.position;
            Quaternion headAtStart = head.localRotation;
            Quaternion tailAtStart = tail.localRotation;
            float minimumX = float.MaxValue;
            float maximumX = float.MinValue;
            float minimumY = float.MaxValue;
            float maximumY = float.MinValue;
            float headTurn = 0f;
            float tailTurn = 0f;

            for (int frame = 0; frame < OBSERVE_FRAMES; frame++)
            {
                _creaturePoser.Pose(body, true, FRAME, _world);

                minimumX = Mathf.Min(minimumX, hips.position.x);
                maximumX = Mathf.Max(maximumX, hips.position.x);
                minimumY = Mathf.Min(minimumY, hips.position.y);
                maximumY = Mathf.Max(maximumY, hips.position.y);
                headTurn = Mathf.Max(headTurn, Quaternion.Angle(headAtStart, head.localRotation));
                tailTurn = Mathf.Max(tailTurn, Quaternion.Angle(tailAtStart, tail.localRotation));

                Assert.LessOrEqual(Vector3.Distance(rootPosition, body.Root.transform.position), POSITION_TOLERANCE, "idle moves root");
                AssertPlantedFeet(body, plantedFeet);
            }

            Assert.Greater(maximumX - minimumX, _species.Idle.WeightShiftDistance, "weight shift is not visible");
            Assert.Greater(maximumY - minimumY, _species.Idle.BreathHeight * 0.5f, "body does not breathe");
            Assert.Greater(headTurn, _species.Idle.HeadYawDegrees * 0.5f, "head does not look around");
            Assert.Greater(tailTurn, _species.Idle.TailYawDegrees * 0.5f, "tail is still");
        }

        [Test]
        public void Attack_FadesIdleAndKeepsTheAuthoredBonePose()
        {
            CreatureBody body = Assemble();
            CreatureBody reference = Assemble();

            PoseFrames(body, SETTLE_FRAMES);

            CreatureActionPose bite = new CreatureActionPose(0f, 11f, -8f, 13f, 24f);
            body.ActionPose = bite;
            reference.ActionPose = bite;
            body.IsPerformingAction = true;
            reference.IsPerformingAction = true;
            _creaturePoser.Pose(body, true, FRAME, _world);

            Assert.That(body.Idle.Weight, Is.InRange(0.1f, 0.99f), "idle must fade smoothly");

            PoseFrames(body, RELEASE_FRAMES);
            PoseFrames(reference, RELEASE_FRAMES);

            Assert.AreEqual(0f, body.Idle.Weight, "idle remained during attack");

            foreach (CreatureBone bone in new[] { CreatureBone.Spine, CreatureBone.Chest, CreatureBone.Neck, CreatureBone.Head, CreatureBone.Jaw, CreatureBone.Tail })
            {
                float difference = Quaternion.Angle(body.Rig.BoneOf(bone).localRotation, reference.Rig.BoneOf(bone).localRotation);

                Assert.LessOrEqual(difference, ANGLE_TOLERANCE, "idle changes combat bone " + bone);
            }

            body.IsPerformingAction = false;
            body.ActionPose = default(CreatureActionPose);
            PoseFrames(body, SETTLE_FRAMES);

            Assert.AreEqual(1f, body.Idle.Weight, "idle did not return after attack");
        }

        [Test]
        public void Running_FadesIdleAndStoppingRestoresIt()
        {
            CreatureBody body = Assemble();

            PoseFrames(body, SETTLE_FRAMES);

            Transform networkRoot = body.Root.transform.parent;

            for (int frame = 0; frame < RELEASE_FRAMES; frame++)
            {
                networkRoot.position += Vector3.forward * (RUN_SPEED * FRAME);
                _creaturePoser.Pose(body, true, FRAME, _world);
            }

            Assert.AreEqual(0f, body.Idle.Weight, "idle remained while running");

            PoseFrames(body, SETTLE_FRAMES);

            Assert.AreEqual(1f, body.Idle.Weight, "idle did not return after stopping");
        }

        [Test]
        public void Stagger_UsesItsOwnHeadMotionAndIdleReturnsAfterIt()
        {
            CreatureBody body = Assemble();
            StaggerHeadSettings settings = new StaggerHeadSettings();

            PoseFrames(body, SETTLE_FRAMES);

            for (int frame = 0; frame < RELEASE_FRAMES; frame++)
                _creaturePoser.Pose(body, true, FRAME, _world, true, settings);

            Assert.AreEqual(0f, body.Idle.Weight, "idle conflicts with stagger");
            Assert.Greater(body.HeadStagger.Weight, 0f, "head does not show stagger");

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
                _creaturePoser.Pose(body, true, FRAME, _world, false, settings);

            Assert.AreEqual(1f, body.Idle.Weight, "idle did not return after stagger");
            Assert.AreEqual(0f, body.HeadStagger.Weight, "stagger remained after its phase");
        }

        [Test]
        public void Airborne_FadesTheStandingPose()
        {
            CreatureIdleMotion motion = new CreatureIdleMotion();

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
                motion.Advance(_species.Idle, 0f, true, false, false, FRAME);

            for (int frame = 0; frame < RELEASE_FRAMES; frame++)
                motion.Advance(_species.Idle, 0f, false, false, false, FRAME);

            Assert.AreEqual(0f, motion.Weight);
        }

        [Test]
        public void DisabledSpecies_PreservesItsExistingPose()
        {
            CreatureIdleAnimationSettings disabled = new CreatureIdleAnimationSettings();
            CreatureIdleMotion motion = new CreatureIdleMotion();

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
                motion.Advance(disabled, 0f, true, false, false, FRAME);

            Assert.AreEqual(0f, motion.Weight);
        }

        [Test]
        public void Composer_RebuildsEveryIdleAdditionWithoutAccumulatingTurns()
        {
            CreatureBody body = Assemble();
            IdleBaseLayer lower = new IdleBaseLayer(body.Rig);
            IPoseLayer[] layers = { lower, new CreatureIdleLayer(body.Idle) };
            PoseFrame poseFrame = FrameOf(body);
            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            Transform head = body.Rig.BoneOf(CreatureBone.Head);

            for (int frame = 0; frame < OBSERVE_FRAMES; frame++)
            {
                body.Idle.Advance(_species.Idle, 0f, true, false, false, FRAME);
                body.BreathSeconds = (body.BreathSeconds + FRAME) % _species.BreathSeconds;
                body.Idle.PreparePose(body);
                Assert.IsTrue(body.Idle.TryGetLocalPose(body.Rig.Definition.RootBone, body.Rig, out Vector3 offset, out Quaternion rootTurn));
                Assert.IsTrue(body.Idle.TryGetLocalPose(CreatureBone.Head, body.Rig, out Vector3 headOffset, out Quaternion headTurn));

                _composer.Compose(layers, poseFrame);

                Assert.LessOrEqual(Vector3.Distance(lower.RootPosition + offset, hips.localPosition), POSITION_TOLERANCE);
                Assert.LessOrEqual(Quaternion.Angle(lower.RootRotation * rootTurn, hips.localRotation), ANGLE_TOLERANCE);
                Assert.LessOrEqual(Quaternion.Angle(lower.HeadRotation * headTurn, head.localRotation), ANGLE_TOLERANCE);
                Assert.AreEqual(Vector3.zero, headOffset);
                TransformPose[] once = Capture(body);
                _composer.Compose(layers, poseFrame);
                AssertUnchanged(once);
            }
        }

        [Test]
        public void PreparingAndQueryingIdle_LeavesTheCurrentPoseAndClocksUntouched()
        {
            CreatureBody body = Assemble();
            PoseFrames(body, SETTLE_FRAMES);
            TransformPose[] before = Capture(body);
            float weightBefore = body.Idle.Weight;
            float breathBefore = body.BreathSeconds;
            Assert.IsTrue(body.Idle.TryGetLocalPose(body.Rig.Definition.RootBone, body.Rig, out Vector3 firstOffset, out Quaternion firstRootTurn));
            Assert.IsTrue(body.Idle.TryGetLocalPose(CreatureBone.Head, body.Rig, out Vector3 firstHeadOffset, out Quaternion firstHeadTurn));

            for (int query = 0; query < SETTLE_FRAMES; query++)
            {
                body.Idle.PreparePose(body);
                Assert.IsTrue(body.Idle.TryGetLocalPose(body.Rig.Definition.RootBone, body.Rig, out Vector3 offset, out Quaternion rootTurn));
                Assert.IsTrue(body.Idle.TryGetLocalPose(CreatureBone.Head, body.Rig, out Vector3 headOffset, out Quaternion headTurn));
                Assert.AreEqual(firstOffset, offset);
                Assert.AreEqual(firstHeadOffset, headOffset);
                Assert.LessOrEqual(Quaternion.Angle(firstRootTurn, rootTurn), ANGLE_TOLERANCE);
                Assert.LessOrEqual(Quaternion.Angle(firstHeadTurn, headTurn), ANGLE_TOLERANCE);
            }

            Assert.AreEqual(weightBefore, body.Idle.Weight);
            Assert.AreEqual(breathBefore, body.BreathSeconds);
            AssertUnchanged(before);
        }

        [Test]
        public void Reset_PreservesTheFrozenFrameAndRestartsTheMotionClocks()
        {
            CreatureBody body = Assemble();
            PoseFrames(body, SETTLE_FRAMES);
            TransformPose[] frozen = Capture(body);
            float breathBefore = body.BreathSeconds;
            body.Idle.Reset();

            Assert.AreEqual(0f, body.Idle.Weight);
            Assert.AreEqual(breathBefore, body.BreathSeconds);
            Assert.IsFalse(body.Idle.TryGetLocalPose(body.Rig.Definition.RootBone, body.Rig, out Vector3 clearedOffset, out Quaternion clearedTurn));
            Assert.AreEqual(Vector3.zero, clearedOffset);
            Assert.LessOrEqual(Quaternion.Angle(Quaternion.identity, clearedTurn), ANGLE_TOLERANCE);
            AssertUnchanged(frozen);
            CreatureIdleMotion fresh = new CreatureIdleMotion();
            float stepSeconds = _species.Idle.FadeInSeconds / FADE_STEPS;

            for (int step = 0; step < FADE_STEPS; step++)
            {
                body.Idle.Advance(_species.Idle, 0f, true, false, false, stepSeconds);
                fresh.Advance(_species.Idle, 0f, true, false, false, stepSeconds);
                body.Idle.PreparePose(body);
                fresh.PreparePose(body);
                Assert.AreEqual(fresh.Weight, body.Idle.Weight);

                foreach (CreatureRigSlot slot in body.Rig.Definition.Slots)
                {
                    bool hasExpected = fresh.TryGetLocalPose(slot.Slot, body.Rig, out Vector3 expectedOffset, out Quaternion expectedTurn);
                    bool hasActual = body.Idle.TryGetLocalPose(slot.Slot, body.Rig, out Vector3 offset, out Quaternion turn);

                    Assert.AreEqual(hasExpected, hasActual, slot.Slot.ToString());
                    Assert.AreEqual(expectedOffset, offset, slot.Slot.ToString());
                    Assert.LessOrEqual(Quaternion.Angle(expectedTurn, turn), ANGLE_TOLERANCE, slot.Slot.ToString());
                }
            }

            AssertUnchanged(frozen);
        }

        [TestCase(1f)]
        [TestCase(0.72f)]
        public void IdlePeak_UsesBodyAxesAndScalesItsOffsetOnce(float scale)
        {
            CreatureBody body = Assemble();
            CreatureRigView rig = body.Rig;
            CreatureBone rootBone = rig.Definition.RootBone;
            rig.transform.rotation = Quaternion.Euler(0f, BODY_YAW, 0f);
            rig.transform.localScale = Vector3.one * scale;
            body.BreathSeconds = _species.BreathSeconds * HALF_CYCLE;
            body.Idle.Advance(_species.Idle, 0f, true, false, false, _species.Idle.WeightShiftSeconds * QUARTER_CYCLE);
            body.Idle.PreparePose(body);
            Vector3 restPoint = rig.transform.TransformPoint(rig.RestPositionOf(rootBone));
            Vector3 expectedPoint = restPoint + scale * (rig.transform.right * _species.Idle.WeightShiftDistance + rig.transform.up * _species.Idle.BreathHeight);
            Quaternion rock = Quaternion.AngleAxis(-_species.Idle.WeightShiftRollDegrees, Vector3.forward);
            Quaternion expectedRotation = rig.transform.rotation * rock * rig.RestRotationOf(rootBone);
            IPoseLayer[] layers = { new CreatureIdleLayer(body.Idle) };
            PoseFrame frame = FrameOf(body);

            _composer.Compose(layers, frame);

            Transform hips = rig.BoneOf(rootBone);
            Assert.AreEqual(1f, body.Idle.Weight);
            Assert.LessOrEqual(Vector3.Distance(expectedPoint, hips.position), POSITION_TOLERANCE);
            Assert.LessOrEqual(Quaternion.Angle(expectedRotation, hips.rotation), ANGLE_TOLERANCE);
        }

        private CreatureBody Assemble()
        {
            Scene previous = (Scene)_getTarget.Invoke(null, null);

            try
            {
                _setTarget.Invoke(null, new object[] { _preview });
                Vector3 feet = new Vector3(0f, MovementTestWorld.GROUND_HEIGHT, 0f);
                GameObject networkRoot = new GameObject("Idle test network root");
                _created.Add(networkRoot);
                CreatureBody body = new CreatureAssembler(null, _objects,
                    bonePlacementDependency: _testComposition.Get<BonePlacement>(),
                    creatureLayerOrderFactoryDependency: _testComposition.Get<CreatureLayerOrderFactory>(),
                    creatureLegLayoutDependency: _testComposition.Get<CreatureLegLayout>(),
                    creatureWingFinderDependency: _testComposition.Get<CreatureWingFinder>(),
                    footCadenceDependency: _testComposition.Get<FootCadence>(),
                    footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(),
                    footLegIndicesDependency: _testComposition.Get<FootLegIndices>(),
                    footMotionDependency: _testComposition.Get<FootMotion>(),
                    footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                    footPairTargetsDependency: _testComposition.Get<FootPairTargets>(),
                    footReachDependency: _testComposition.Get<FootReach>(),
                    footReachLimitDependency: _testComposition.Get<FootReachLimit>(),
                    footStepperDependency: _testComposition.Get<FootStepper>(),
                    footTurnRulesDependency: _testComposition.Get<FootTurnRules>(),
                    genericPoseLayerOrderDependency: _testComposition.Get<GenericPoseLayerOrder>(),
                    groundWingSupportPoseDependency: _testComposition.Get<GroundWingSupportPose>(),
                    humanRestSizeReaderDependency: _testComposition.Get<HumanRestSizeReader>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(),
                    stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(),
                    wallPawPlacementDependency: _testComposition.Get<WallPawPlacement>(),
                    boneBlenderDependency: _testComposition.Get<BoneBlender>(),
                    dodgePoseDependency: _dodgePose,
                    container: new AuthoringComposition().Container
                ).Assemble(_species, feet, Quaternion.identity);
                _bodies.Add(body);
                Assert.AreEqual(_preview, networkRoot.scene);
                Assert.AreEqual(_preview, body.Root.scene);
                networkRoot.transform.position = feet;
                body.Root.transform.SetParent(networkRoot.transform, false);
                body.Root.transform.localPosition = Vector3.zero;

                return body;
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

        private void PoseFrames(CreatureBody body, int frameCount)
        {
            for (int frame = 0; frame < frameCount; frame++)
                _creaturePoser.Pose(body, true, FRAME, _world);
        }

        private PoseFrame FrameOf(CreatureBody body)
        {
            PoseClock clock = new PoseClock(0u, 0f, 0f, 0f);

            return new PoseFrame(body.Rig, _world, clock, movementStepDependency: _testComposition.Get<MovementStep>());
        }

        private TransformPose[] Capture(CreatureBody body)
        {
            Transform[] transforms = body.Root.GetComponentsInChildren<Transform>();
            TransformPose[] poses = new TransformPose[transforms.Length];

            for (int index = 0; index < transforms.Length; index++)
                poses[index] = new TransformPose(transforms[index]);

            return poses;
        }

        private void AssertUnchanged(TransformPose[] poses)
        {
            foreach (TransformPose pose in poses)
            {
                Assert.LessOrEqual(Vector3.Distance(pose.Position, pose.Bone.localPosition), POSITION_TOLERANCE, pose.Bone.name);
                Assert.LessOrEqual(Quaternion.Angle(pose.Rotation, pose.Bone.localRotation), ANGLE_TOLERANCE, pose.Bone.name);
                Assert.AreEqual(pose.Scale, pose.Bone.localScale, pose.Bone.name);
            }
        }

        private Vector3[] FootPositionsOf(CreatureBody body)
        {
            Vector3[] positions = new Vector3[body.FootBones.Length];

            for (int index = 0; index < positions.Length; index++)
                positions[index] = body.Rig.BoneOf(body.FootBones[index]).position;

            return positions;
        }

        private void AssertPlantedFeet(CreatureBody body, Vector3[] plantedFeet)
        {
            for (int index = 0; index < plantedFeet.Length; index++)
            {
                Vector3 foot = body.Rig.BoneOf(body.FootBones[index]).position;

                Assert.LessOrEqual(Vector3.Distance(plantedFeet[index], foot), POSITION_TOLERANCE, "idle moves paw " + index);
            }
        }

        private readonly struct TransformPose
        {
            public TransformPose(Transform bone)
            {
                Bone = bone;
                Position = bone.localPosition;
                Rotation = bone.localRotation;
                Scale = bone.localScale;
            }

            public Transform Bone { get; }
            public Vector3 Position { get; }
            public Quaternion Rotation { get; }
            public Vector3 Scale { get; }
        }

        private sealed class IdleBaseLayer : IPoseLayer
        {
            private readonly CreatureBone _rootBone;

            public IdleBaseLayer(CreatureRigView rig)
            {
                _rootBone = rig.Definition.RootBone;
                RootPosition = rig.RestLocalPositionOf(_rootBone) + new Vector3(0.13f, 0.17f, 0.23f);
                RootRotation = Quaternion.Euler(12f, 14f, 16f) * rig.RestLocalRotationOf(_rootBone);
                HeadRotation = Quaternion.Euler(-15f, -30f, 9f) * rig.RestLocalRotationOf(CreatureBone.Head);
            }

            public PoseLayerKind Kind => PoseLayerKind.BodyMotion;

            public Vector3 RootPosition { get; }
            public Quaternion RootRotation { get; }
            public Quaternion HeadRotation { get; }

            public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
            {
                target = default(BoneTarget);

                if (bone == _rootBone)
                {
                    target = new BoneTarget(RootPosition, true, RootRotation, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true);

                    return true;
                }

                if (bone != CreatureBone.Head)
                    return false;

                target = new BoneTarget(UnityEngine.Vector3.zero, false, HeadRotation, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true);

                return true;
            }
        }
    }
}
