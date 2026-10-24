using System;
using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Creatures.Poses;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Creatures
{
    [TestFixture]
    public sealed class CreaturePoseComposerTests
    {
        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Werewolf/Werewolf.asset";
        private const string INVALID_ORDER_MESSAGE = "CreatureSpecies: pose layer order must list each creature layer exactly once; using the default order.";
        private const string ORDER_PROPERTY = "_layerOrder";
        private const float FRAME_SECONDS = 1f / 60f;
        private const float POSITION_TOLERANCE = 0.00001f;
        private const float ROTATION_TOLERANCE = 0.001f;
        private const float RUN_SPEED = 5f;
        private const float AIR_HEIGHT = 0.3f;
        private const float SWIM_FRAME_SECONDS = 0.05f;
        private const float PARENT_YAW = 73f;
        private const float MIN_VISIBLE_TURN = 0.1f;
        private const int COMPARED_FRAMES = 180;
        private const int AIR_START = 45;
        private const int AIR_END = 60;
        private const int SWIM_START = 90;
        private const int SWIM_END = 120;
        private const int STAGGER_START = 130;
        private const int STAGGER_END = 150;
        private const int IDLE_FRAMES = 30;
        private const int LIVE_ORDER_FRAMES = 10;
        private const int QUERY_COUNT = 3;
        private const int LAYER_COUNT = 7;
        private const int FIRST_PAIR = 0;
        private const int FIRST_LAYER = 0;
        private const int NO_LEG = -1;

        private readonly PoseLayerKind[] _defaultOrder =
        {
            PoseLayerKind.BodyMotion, PoseLayerKind.Tail, PoseLayerKind.Strike,
            PoseLayerKind.Idle, PoseLayerKind.StaggerHead, PoseLayerKind.Stepper, PoseLayerKind.Swim
        };

        private readonly BindingFlags _methodFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly MethodInfo _setTarget;
        private readonly MethodInfo _getTarget;
        private readonly MethodInfo _clearTarget;
        private readonly Vector3 _lowerOffset = new Vector3(0.13f, 0.17f, 0.23f);
        private readonly Quaternion _lowerTurn = Quaternion.Euler(12f, 14f, 16f);
        private readonly List<CreatureBody> _bodies = new List<CreatureBody>();

        private Scene _preview;
        private GameObjectFactory _objects;
        private MovementTestWorld _world;
        private CreatureSpecies _source;
        private CreatureSpecies _species;
        private string _sourceBefore;
        private bool _sourceWasDirty;
        private SceneState[] _scenes;
        private readonly CreatureLayerOrderFactory _creatureLayerOrderFactory;
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CreaturePoseComposerTests()
        {
            _setTarget = typeof(EditorSceneManager).GetMethod("SetTargetSceneForNewGameObjects", _methodFlags, null, new[] { typeof(Scene) }, null);
            _getTarget = typeof(EditorSceneManager).GetMethod("GetTargetSceneForNewGameObjects", _methodFlags);
            _clearTarget = typeof(EditorSceneManager).GetMethod("ClearTargetSceneForNewGameObjects", _methodFlags);
            _creatureLayerOrderFactory = _testComposition.Get<CreatureLayerOrderFactory>();
        }

        [SetUp]
        public void SetUp()
        {
            Assert.NotNull(_setTarget);
            Assert.NotNull(_getTarget);
            Assert.NotNull(_clearTarget);
            _scenes = new SceneState[SceneManager.sceneCount];

            for (int index = 0; index < _scenes.Length; index++)
                _scenes[index] = new SceneState(SceneManager.GetSceneAt(index));

            _source = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);
            _sourceBefore = EditorJsonUtility.ToJson(_source);
            _sourceWasDirty = EditorUtility.IsDirty(_source);
            _species = Object.Instantiate(_source);
            _preview = EditorSceneManager.NewPreviewScene();
            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            _world = new MovementTestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (CreatureBody body in _bodies)
                body.Destroy();

            _bodies.Clear();
            _objects.Dispose();
            _world.Dispose();
            EditorSceneManager.ClosePreviewScene(_preview);
            Object.DestroyImmediate(_species);
            Assert.AreEqual(_sourceBefore, EditorJsonUtility.ToJson(_source));
            Assert.AreEqual(_sourceWasDirty, EditorUtility.IsDirty(_source));

            foreach (SceneState scene in _scenes)
                scene.AssertUnchanged();
        }

        [Test]
        public void EveryCreatureLayer_UsesTheCommonInterfaceWithoutHumanoidFrameData()
        {
            CreatureBody body = Assemble();
            Drive(body, true);
            PoseFrame frame = FrameOf(body);

            Assert.IsFalse(frame.HasHumanoidPose);
            Assert.AreEqual(LAYER_COUNT, body.Pose.Layers.Count);
            CollectionAssert.AreEqual(_defaultOrder, KindsOf(body));

            foreach (IPoseLayer layer in body.Pose.Layers)
            {
                Assert.NotNull(layer);

                foreach (CreatureRigSlot slot in body.Rig.Definition.Slots)
                    Assert.DoesNotThrow(() => layer.TryGetTarget(slot.Slot, frame, out BoneTarget _));
            }
        }

        [TestCase(CreatureBone.LeftFrontFoot, 0)]
        [TestCase(CreatureBone.RightFrontFoot, 1)]
        [TestCase(CreatureBone.LeftFoot, 2)]
        [TestCase(CreatureBone.RightFoot, 3)]
        public void EachFootBone_UsesItsOwnLegAndWorldTarget(CreatureBone bone, int expectedLeg)
        {
            CreatureBody body = Assemble();
            Drive(body, true);
            PoseFrame frame = FrameOf(body);

            Assert.AreEqual(expectedLeg, body.Feet.LegOf(bone));
            Assert.AreEqual(NO_LEG, body.Feet.LegOf(CreatureBone.Head));
            Assert.IsTrue(body.Feet.TryGetTarget(bone, frame, out BoneTarget target));
            AssertPoint((Vector3)body.Feet.FootOf(expectedLeg), target.Position);
            Assert.AreEqual(BoneTarget.FULL_WEIGHT, target.Weight);
            Assert.IsFalse(target.IsInParentAxes);
        }

        [Test]
        public void RepeatedTargetQueries_DoNotChangeClocksFeetBonesOrTheNextFrame()
        {
            CreatureBody queried = Assemble();
            CreatureBody unqueried = Assemble();

            for (int frameIndex = 0; frameIndex < COMPARED_FRAMES; frameIndex++)
            {
                bool airborne = frameIndex >= AIR_START && frameIndex < AIR_END;
                bool swimming = frameIndex >= SWIM_START && frameIndex < SWIM_END;
                bool staggered = frameIndex >= STAGGER_START && frameIndex < STAGGER_END;
                Vector3 root = StartRoot() + Vector3.forward * (RUN_SPEED * frameIndex * FRAME_SECONDS);
                root.y += airborne ? AIR_HEIGHT : 0f;
                queried.Root.transform.position = root;
                unqueried.Root.transform.position = root;
                Drive(queried, airborne == false, staggered, swimming);
                Drive(unqueried, airborne == false, staggered, swimming);
                TransformPose[] before = Capture(queried);
                PoseFrame frame = FrameOf(queried);

                foreach (IPoseLayer layer in queried.Pose.Layers)
                {
                    foreach (CreatureRigSlot slot in queried.Rig.Definition.Slots)
                    {
                        bool hasFirst = layer.TryGetTarget(slot.Slot, frame, out BoneTarget first);

                        for (int query = 0; query < QUERY_COUNT; query++)
                        {
                            bool hasRepeated = layer.TryGetTarget(slot.Slot, frame, out BoneTarget repeated);
                            Assert.AreEqual(hasFirst, hasRepeated);

                            if (hasFirst)
                                AssertTarget(first, repeated);
                        }
                    }
                }

                AssertPoses(before, Capture(queried));
                AssertSameState(unqueried, queried);
                AssertPoses(Capture(unqueried), Capture(queried));
            }
        }

        [Test]
        public void IdleAddition_InheritsTheLowerLocalPoseAndDoesNotAccumulate()
        {
            CreatureBody body = Assemble();
            body.Root.transform.rotation = Quaternion.Euler(0f, PARENT_YAW, 0f);

            for (int frame = 0; frame < IDLE_FRAMES; frame++)
            {
                body.BreathSeconds += FRAME_SECONDS;
                body.Idle.Advance(_species.Idle, 0f, true, false, false, FRAME_SECONDS);
            }

            body.Idle.PreparePose(body);
            CreatureBone rootBone = body.Rig.Definition.RootBone;
            Vector3 lowerPosition = body.Rig.RestLocalPositionOf(rootBone) + _lowerOffset;
            Quaternion lowerRotation = _lowerTurn * body.Rig.RestLocalRotationOf(rootBone);
            Assert.IsTrue(body.Idle.TryGetLocalPose(rootBone, body.Rig, out Vector3 offset, out Quaternion turn));
            IPoseLayer[] layers =
            {
                new LowerPoseLayer(body, lowerPosition, lowerRotation, _lowerOffset),
                new CreatureIdleLayer(body.Idle)
            };
            PoseComposer composer = new PoseComposer(boneBlenderDependency: _testComposition.Get<BoneBlender>());
            PoseFrame frameData = FrameOf(body);

            composer.Compose(layers, frameData);

            Transform hips = body.Rig.BoneOf(rootBone);
            AssertPoint(lowerPosition + offset, hips.localPosition);
            AssertRotation(lowerRotation * turn, hips.localRotation);
            TransformPose[] first = Capture(body);
            composer.Compose(layers, frameData);
            AssertPoses(first, Capture(body));
        }

        [Test]
        public void PartialSwimming_BlendsFromEveryLowerFootBeforeTheHipMoves()
        {
            CreatureBody body = Assemble();
            Drive(body, true);
            body.Swim.Advance(true, body.Root.transform.position, SWIM_FRAME_SECONDS, _species.Swim);
            Assert.Greater(body.Swim.Weight, 0f);
            Assert.Less(body.Swim.Weight, BoneTarget.FULL_WEIGHT);
            CreatureBone rootBone = body.Rig.Definition.RootBone;
            Vector3 hipPosition = body.Rig.RestLocalPositionOf(rootBone) + _lowerOffset;
            Quaternion hipRotation = _lowerTurn * body.Rig.RestLocalRotationOf(rootBone);
            LowerPoseLayer lower = new LowerPoseLayer(body, hipPosition, hipRotation, _lowerOffset);
            CreatureSwimLayer swim = new CreatureSwimLayer(body, bonePlacementDependency: _testComposition.Get<BonePlacement>());
            IPoseLayer[] layers = { lower, swim };
            Vector3[] expected = new Vector3[body.FootBones.Length];

            for (int leg = 0; leg < expected.Length; leg++)
            {
                Vector3 paddle = body.Swim.FootTargetOf(leg, body, _species.Swim);
                expected[leg] = Vector3.Lerp(lower.FootPointOf(leg), paddle, body.Swim.Weight);
            }

            PoseFrame frame = FrameOf(body);
            new PoseComposer(boneBlenderDependency: _testComposition.Get<BoneBlender>()).Compose(layers, frame);

            for (int leg = 0; leg < expected.Length; leg++)
            {
                AssertPoint(expected[leg], body.Rig.BoneOf(body.FootBones[leg]).position);
                Assert.IsTrue(swim.TryGetTarget(body.FootBones[leg], frame, out BoneTarget target));
                Assert.AreEqual(BoneTarget.FULL_WEIGHT, target.Weight);
                AssertPoint(expected[leg], target.Position);
            }
        }

        [Test]
        public void ChangedSpeciesOrder_IsAdoptedOnTheNextDriveWithoutRestartingClocks()
        {
            CreatureBody body = Assemble();

            for (int frame = 0; frame < LIVE_ORDER_FRAMES; frame++)
                Drive(body, true);

            float breathBefore = body.BreathSeconds;
            float idleBefore = body.Idle.Weight;
            PoseLayerKind[] order = _creatureLayerOrderFactory.DefaultLayerOrder();
            Array.Reverse(order);
            SetOrder(order);

            Drive(body, true);

            CollectionAssert.AreEqual(order, KindsOf(body));
            Assert.AreEqual((breathBefore + FRAME_SECONDS) % _species.BreathSeconds, body.BreathSeconds);
            Assert.Greater(body.Idle.Weight, idleBefore);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void InvalidOrder_ReportsTheProblemAndUsesEveryDefaultLayerOnce(int invalidCase)
        {
            PoseLayerKind[] order = _creatureLayerOrderFactory.DefaultLayerOrder();

            if (invalidCase == 0)
                order[FIRST_LAYER] = order[order.Length - 1];
            else if (invalidCase == 1)
                order[FIRST_LAYER] = PoseLayerKind.Bow;
            else
                Array.Resize(ref order, order.Length - 1);

            SetOrder(order);
            LogAssert.Expect(LogType.Error, INVALID_ORDER_MESSAGE);
            CreatureBody body = Assemble();

            CollectionAssert.AreEqual(_defaultOrder, KindsOf(body));
            CollectionAssert.AreEqual(order, _species.LayerOrder);
        }

        [Test]
        public void DeathReset_RemovesOnlyTheHeadReactionAndLeavesTheRestOfTheFrameFrozen()
        {
            CreatureBody body = Assemble();

            for (int frame = 0; frame < IDLE_FRAMES; frame++)
                Drive(body, true, true);

            Assert.Greater(body.HeadStagger.Weight, 0f);
            Transform head = body.Rig.BoneOf(CreatureBone.Head);
            Quaternion beforeHead = head.localRotation;
            TransformPose[] before = Capture(body);
            float breathBefore = body.BreathSeconds;
            float gaitBefore = body.Feet.GaitPhase;

            body.ResetStaggerPose();

            Assert.AreEqual(0f, body.HeadStagger.Weight);
            Assert.Greater(Quaternion.Angle(beforeHead, head.localRotation), MIN_VISIBLE_TURN);
            Assert.AreEqual(breathBefore, body.BreathSeconds);
            Assert.AreEqual(gaitBefore, body.Feet.GaitPhase);
            AssertLocalPosesExceptHead(before, Capture(body), head.name);
            TransformPose[] once = Capture(body);
            body.ResetStaggerPose();
            AssertPoses(once, Capture(body));
        }

        private CreatureBody Assemble()
        {
            Scene previous = (Scene)_getTarget.Invoke(null, null);

            try
            {
                _setTarget.Invoke(null, new object[] { _preview });
                CreatureBody body = new CreatureAssembler(null, _objects, bonePlacementDependency: _testComposition.Get<BonePlacement>(), creatureLayerOrderFactoryDependency: _creatureLayerOrderFactory, creatureLegLayoutDependency: _testComposition.Get<CreatureLegLayout>(), creatureWingFinderDependency: _testComposition.Get<CreatureWingFinder>(), footCadenceDependency: _testComposition.Get<FootCadence>(), footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(), footLegIndicesDependency: _testComposition.Get<FootLegIndices>(), footMotionDependency: _testComposition.Get<FootMotion>(), footMotionMathDependency: _testComposition.Get<FootMotionMath>(), footPairTargetsDependency: _testComposition.Get<FootPairTargets>(), footReachDependency: _testComposition.Get<FootReach>(), footReachLimitDependency: _testComposition.Get<FootReachLimit>(), footStepperDependency: _testComposition.Get<FootStepper>(), footTurnRulesDependency: _testComposition.Get<FootTurnRules>(), genericPoseLayerOrderDependency: _testComposition.Get<GenericPoseLayerOrder>(), groundWingSupportPoseDependency: _testComposition.Get<GroundWingSupportPose>(), humanRestSizeReaderDependency: _testComposition.Get<HumanRestSizeReader>(), movementStepDependency: _testComposition.Get<MovementStep>(), pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(), stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(), wallPawPlacementDependency: _testComposition.Get<WallPawPlacement>(), boneBlenderDependency: _testComposition.Get<BoneBlender>(), dodgePoseDependency: _dodgePose, container: new AuthoringComposition().Container).Assemble(_species, StartRoot(), Quaternion.identity);
                _bodies.Add(body);
                Assert.AreEqual(_preview, body.Root.scene);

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

        private void Drive(CreatureBody body, bool grounded, bool staggered = false, bool swimming = false)
        {
            PoseClock clock = new PoseClock(0u, 0f, FRAME_SECONDS, 0f);
            body.Pose.Drive(grounded, clock, _world, staggered, _species.Animation.Body.HeadStagger, swimming);
        }

        private PoseFrame FrameOf(CreatureBody body)
        {
            PoseClock clock = new PoseClock(0u, 0f, FRAME_SECONDS, 0f);

            return new PoseFrame(body.Rig, _world, clock, movementStepDependency: _testComposition.Get<MovementStep>());
        }

        private void SetOrder(PoseLayerKind[] order)
        {
            SerializedObject serialized = new SerializedObject(_species);
            SerializedProperty property = serialized.FindProperty(ORDER_PROPERTY);
            property.arraySize = order.Length;

            for (int index = 0; index < order.Length; index++)
                property.GetArrayElementAtIndex(index).intValue = (int)order[index];

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private PoseLayerKind[] KindsOf(CreatureBody body)
        {
            PoseLayerKind[] kinds = new PoseLayerKind[body.Pose.Layers.Count];

            for (int index = 0; index < kinds.Length; index++)
                kinds[index] = body.Pose.Layers[index].Kind;

            return kinds;
        }

        private Vector3 StartRoot()
        {
            return new GroundPositionFinder().At(0.5f, 0.5f);
        }

        private TransformPose[] Capture(CreatureBody body)
        {
            Transform[] transforms = body.Root.GetComponentsInChildren<Transform>();
            TransformPose[] poses = new TransformPose[transforms.Length];

            for (int index = 0; index < poses.Length; index++)
                poses[index] = new TransformPose(transforms[index]);

            return poses;
        }

        private void AssertSameState(CreatureBody expected, CreatureBody actual)
        {
            Assert.AreEqual(expected.BreathSeconds, actual.BreathSeconds);
            Assert.AreEqual(expected.WaveWeight, actual.WaveWeight);
            Assert.AreEqual(expected.Idle.Weight, actual.Idle.Weight);
            Assert.AreEqual(expected.Swim.Weight, actual.Swim.Weight);
            Assert.AreEqual(expected.HeadStagger.Weight, actual.HeadStagger.Weight);
            Assert.AreEqual(expected.HeadStagger.PitchDegrees, actual.HeadStagger.PitchDegrees);
            Assert.AreEqual(expected.HeadStagger.RollDegrees, actual.HeadStagger.RollDegrees);
            Assert.AreEqual(expected.Feet.Mode, actual.Feet.Mode);
            Assert.AreEqual(expected.Feet.GaitPhase, actual.Feet.GaitPhase);
            Assert.AreEqual(expected.Feet.BodyVelocity, actual.Feet.BodyVelocity);

            for (int leg = 0; leg < expected.Feet.LegCount; leg++)
            {
                Assert.AreEqual(expected.Feet.FootOf(leg), actual.Feet.FootOf(leg));
                Assert.AreEqual(expected.Feet.FootHomeOf(leg), actual.Feet.FootHomeOf(leg));
                Assert.AreEqual(expected.Feet.FootYawOf(leg), actual.Feet.FootYawOf(leg));
                Assert.AreEqual(expected.Feet.FootPitchOf(leg), actual.Feet.FootPitchOf(leg));
                Assert.AreEqual(expected.Feet.IsPlanted(leg), actual.Feet.IsPlanted(leg));
            }

            for (int pair = FIRST_PAIR; pair < expected.Feet.PairCount; pair++)
            {
                Assert.AreEqual(expected.Feet.HipOf(pair), actual.Feet.HipOf(pair));
                Assert.AreEqual(expected.Feet.IsPairHopping(pair), actual.Feet.IsPairHopping(pair));
            }
        }

        private void AssertPoses(TransformPose[] expected, TransformPose[] actual)
        {
            Assert.AreEqual(expected.Length, actual.Length);

            for (int index = 0; index < expected.Length; index++)
            {
                Assert.AreEqual(expected[index].Name, actual[index].Name);
                Assert.AreEqual(expected[index].Position, actual[index].Position, actual[index].Name);
                Assert.AreEqual(expected[index].Rotation, actual[index].Rotation, actual[index].Name);
                Assert.AreEqual(expected[index].LocalPosition, actual[index].LocalPosition, actual[index].Name);
                Assert.AreEqual(expected[index].LocalRotation, actual[index].LocalRotation, actual[index].Name);
                Assert.AreEqual(expected[index].Scale, actual[index].Scale, actual[index].Name);
            }
        }

        private void AssertLocalPosesExceptHead(TransformPose[] expected, TransformPose[] actual, string head)
        {
            Assert.AreEqual(expected.Length, actual.Length);

            for (int index = 0; index < expected.Length; index++)
            {
                Assert.AreEqual(expected[index].LocalPosition, actual[index].LocalPosition, actual[index].Name);
                Assert.AreEqual(expected[index].Scale, actual[index].Scale, actual[index].Name);

                if (actual[index].Name != head)
                    Assert.AreEqual(expected[index].LocalRotation, actual[index].LocalRotation, actual[index].Name);
            }
        }

        private void AssertTarget(BoneTarget expected, BoneTarget actual)
        {
            Assert.AreEqual(expected.Position, actual.Position);
            Assert.AreEqual(expected.Rotation, actual.Rotation);
            Assert.AreEqual(expected.Weight, actual.Weight);
            Assert.AreEqual(expected.HasPosition, actual.HasPosition);
            Assert.AreEqual(expected.HasRotation, actual.HasRotation);
            Assert.AreEqual(expected.IsAddition, actual.IsAddition);
            Assert.AreEqual(expected.IsInBoneAxes, actual.IsInBoneAxes);
            Assert.AreEqual(expected.IsInParentAxes, actual.IsInParentAxes);
        }

        private void AssertPoint(Vector3 expected, Vector3 actual)
        {
            Assert.LessOrEqual(Vector3.Distance(expected, actual), POSITION_TOLERANCE);
        }

        private void AssertRotation(Quaternion expected, Quaternion actual)
        {
            Assert.LessOrEqual(Quaternion.Angle(expected, actual), ROTATION_TOLERANCE);
        }

        private sealed class LowerPoseLayer : IPoseLayer
        {
            private readonly Vector3 _lowerOffset;
            private readonly CreatureBody _body;
            private readonly Vector3 _hips;
            private readonly Quaternion _turn;

            public LowerPoseLayer(CreatureBody body, Vector3 hips, Quaternion turn, Vector3 lowerOffset)
            {
                _lowerOffset = lowerOffset;
                _body = body;
                _hips = hips;
                _turn = turn;
            }

            public PoseLayerKind Kind => PoseLayerKind.BodyMotion;

            public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
            {
                target = default(BoneTarget);

                if (bone == frame.Rig.Definition.RootBone)
                {
                    target = new BoneTarget(_hips, true, _turn, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true);

                    return true;
                }

                int leg = _body.Feet.LegOf(bone);

                if (leg < 0)
                    return false;

                target = new BoneTarget(FootPointOf(leg), true, Quaternion.identity, true, BoneTarget.FULL_WEIGHT, false);

                return true;
            }

            public Vector3 FootPointOf(int leg)
            {
                return _body.Root.transform.TransformPoint(_body.Rig.RestPositionOf(_body.FootBones[leg]) + _lowerOffset);
            }
        }

        private readonly struct TransformPose
        {
            public readonly string Name;
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            public readonly Vector3 LocalPosition;
            public readonly Quaternion LocalRotation;
            public readonly Vector3 Scale;

            public TransformPose(Transform transform)
            {
                Name = transform.name;
                Position = transform.position;
                Rotation = transform.rotation;
                LocalPosition = transform.localPosition;
                LocalRotation = transform.localRotation;
                Scale = transform.localScale;
            }
        }

        private sealed class SceneState
        {
            private readonly Scene _scene;
            private readonly bool _dirty;
            private readonly int _roots;

            public SceneState(Scene scene)
            {
                _scene = scene;
                _dirty = scene.isDirty;
                _roots = scene.rootCount;
            }

            public void AssertUnchanged()
            {
                Assert.AreEqual(_dirty, _scene.isDirty, _scene.name);
                Assert.AreEqual(_roots, _scene.rootCount, _scene.name);
            }
        }
    }
}