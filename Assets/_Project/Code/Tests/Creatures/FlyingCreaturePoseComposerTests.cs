using System;
using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Creatures;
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
    public sealed class FlyingCreaturePoseComposerTests
    {
        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Winged/Winged.asset";
        private const string ORDER_PROPERTY = "_layerOrder";
        private const string INVALID_ORDER_MESSAGE = "CreatureSpecies: pose layer order must list each creature layer exactly once; using the default order.";
        private const float FRAME_SECONDS = 1f / 60f;
        private const float AIR_HEIGHT = 2f;
        private const float INITIAL_YAW = 35f;
        private const float HEAD_TEST_YAW = 73f;
        private const float MOVE_PER_FRAME = 0.02f;
        private const float TAKEOFF_LIFT_PER_FRAME = 0.013f;
        private const float POSITION_TOLERANCE = 0.0002f;
        private const float ROTATION_TOLERANCE = 0.01f;
        private const float SETTLED_WEIGHT = 0.99f;
        private const float FULL_TURN = 2f * math.PI;
        private const int LAYER_COUNT = 13;
        private const int QUERY_COUNT = 3;
        private const int COMPARED_FRAMES = 180;
        private const int STAGGER_START = 20;
        private const int LANDING_START = 40;
        private const int TAKEOFF_START = 80;
        private const int SWIM_START = 115;
        private const int SWIM_END = 140;
        private const int SETTLE_FRAMES = 120;
        private const int TAKEOFF_FRAMES = 48;
        private const int LANDING_COUNT = 3;
        private const int WARMUP_FRAMES = 10;
        private const int REINTERRUPT_FRAME = 3;

        private readonly PoseLayerKind[] _defaultOrder =
        {
            PoseLayerKind.BodyMotion, PoseLayerKind.Flight, PoseLayerKind.Wings,
            PoseLayerKind.FlyingStagger, PoseLayerKind.Tail, PoseLayerKind.Strike,
            PoseLayerKind.Idle, PoseLayerKind.StaggerHead, PoseLayerKind.GroundClearance,
            PoseLayerKind.Stepper, PoseLayerKind.Swim, PoseLayerKind.GroundSupport,
            PoseLayerKind.TransitionClearance
        };

        private readonly BindingFlags _sceneMethodFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly BindingFlags _motionFieldFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly MethodInfo _setTarget;
        private readonly MethodInfo _getTarget;
        private readonly MethodInfo _clearTarget;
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
        public FlyingCreaturePoseComposerTests()
        {
            _setTarget = typeof(EditorSceneManager).GetMethod("SetTargetSceneForNewGameObjects", _sceneMethodFlags, null, new[] { typeof(Scene) }, null);
            _getTarget = typeof(EditorSceneManager).GetMethod("GetTargetSceneForNewGameObjects", _sceneMethodFlags);
            _clearTarget = typeof(EditorSceneManager).GetMethod("ClearTargetSceneForNewGameObjects", _sceneMethodFlags);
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
            Assert.NotNull(_source);
            _sourceBefore = EditorJsonUtility.ToJson(_source);
            _sourceWasDirty = EditorUtility.IsDirty(_source);
            _species = Object.Instantiate(_source);
            SetOrder(_creatureLayerOrderFactory.DefaultWingLayerOrder());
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
        public void EveryWingedLayer_UsesTheCommonInterfaceWithoutHumanoidFrameData()
        {
            CreatureBody body = Assemble();
            Drive(body, false);
            PoseFrame frame = FrameOf(body);

            Assert.IsTrue(body.HasWings);
            Assert.IsFalse(frame.HasHumanoidPose);
            Assert.AreSame(body.Rig, frame.Rig);
            Assert.AreEqual(LAYER_COUNT, body.Pose.Layers.Count);
            CollectionAssert.AreEqual(_defaultOrder, _creatureLayerOrderFactory.DefaultWingLayerOrder());
            CollectionAssert.AreEqual(_defaultOrder, KindsOf(body));

            foreach (IPoseLayer layer in body.Pose.Layers)
            {
                Assert.NotNull(layer);

                foreach (CreatureRigSlot slot in body.Rig.Definition.Slots)
                    Assert.DoesNotThrow(() => layer.TryGetTarget(slot.Slot, frame, out BoneTarget _));
            }
        }

        [Test]
        public void RepeatedTargetQueries_DoNotChangeThePoseMotionStateOrNextFrame()
        {
            CreatureBody queried = Assemble();
            CreatureBody unqueried = Assemble();

            for (int frameIndex = 0; frameIndex < COMPARED_FRAMES; frameIndex++)
            {
                bool swimming = frameIndex >= SWIM_START && frameIndex < SWIM_END;
                bool grounded = frameIndex >= LANDING_START && frameIndex < TAKEOFF_START || frameIndex >= SWIM_END;
                bool staggered = frameIndex >= STAGGER_START && frameIndex < TAKEOFF_START;
                Vector3 position = StartRoot(grounded == false) + Vector3.forward * (MOVE_PER_FRAME * frameIndex);
                Quaternion rotation = Quaternion.Euler(0f, INITIAL_YAW + frameIndex, 0f);
                queried.Root.transform.SetPositionAndRotation(position, rotation);
                unqueried.Root.transform.SetPositionAndRotation(position, rotation);
                queried.IsFlightRequested = staggered == false && frameIndex < SWIM_END;
                unqueried.IsFlightRequested = queried.IsFlightRequested;
                Drive(queried, grounded, staggered, swimming);
                Drive(unqueried, grounded, staggered, swimming);
                TransformPose[] before = Capture(queried);
                Dictionary<string, float> motionBefore = CaptureMotionFloats(queried);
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
                AssertMotionFloats(motionBefore, queried);
                AssertMotionFloats(CaptureMotionFloats(unqueried), queried);
                AssertSameFeet(unqueried, queried);
                AssertPoses(Capture(unqueried), Capture(queried));
            }
        }

        [Test]
        public void FlightHead_WithSwimmingBeneathPassesSmoothsThePreviousLocalTurnOnce()
        {
            CreatureBody body = Assemble();
            Drive(body, false);
            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            Transform head = body.Rig.BoneOf(CreatureBone.Head);
            Quaternion previousHeadLocal = head.localRotation;
            Quaternion parentFromHips = Quaternion.Inverse(hips.rotation) * head.parent.rotation;
            body.Root.transform.rotation = Quaternion.Euler(0f, HEAD_TEST_YAW, 0f);
            body.Root.transform.position += Vector3.forward * MOVE_PER_FRAME;

            Drive(body, false, swimming: true);

            Assert.Greater(body.Swim.Weight, 0f);
            Assert.Less(body.Swim.Weight, BoneTarget.FULL_WEIGHT);
            float beat = -math.cos(FULL_TURN * body.Wings.Phase);
            float noseUp = body.Flight.NoseUpDegrees + _species.Wings.BodyRockDegrees * beat;
            Quaternion attitude = Quaternion.AngleAxis(-body.Flight.BankDegrees, Vector3.forward) * Quaternion.AngleAxis(-noseUp, Vector3.right);
            Quaternion flightHips = body.Rig.transform.rotation * attitude * body.Rig.RestRotationOf(body.Rig.Definition.RootBone);
            Quaternion flightParent = flightHips * parentFromHips;
            Quaternion levelHead = body.Rig.transform.rotation * body.Rig.RestRotationOf(CreatureBone.Head);
            Quaternion smoothed = Quaternion.Slerp(flightParent * previousHeadLocal, levelHead, _species.Wings.HeadSteadyShare);
            Quaternion expectedLocal = Quaternion.Inverse(flightParent) * smoothed;

            AssertRotation(expectedLocal, head.localRotation);
        }

        [Test]
        public void ChangedWingedOrder_IsAdoptedWithoutRestartingMotionClocks()
        {
            CreatureBody body = Assemble();

            for (int frame = 0; frame < WARMUP_FRAMES; frame++)
                Drive(body, false);

            Dictionary<string, float> before = CaptureMotionFloats(body);
            List<PoseLayerKind> order = new List<PoseLayerKind>(_defaultOrder);
            order.Remove(PoseLayerKind.Wings);
            order.Add(PoseLayerKind.Wings);
            SetOrder(order.ToArray());

            Drive(body, false, seconds: 0f);

            CollectionAssert.AreEqual(order, KindsOf(body));
            AssertMotionFloats(before, body);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void InvalidWingedOrder_FallsBackToEachRequiredLayerAndReportsOnce(int invalidCase)
        {
            PoseLayerKind[] order = _creatureLayerOrderFactory.DefaultWingLayerOrder();

            if (invalidCase == 0)
                order[0] = order[order.Length - 1];
            else if (invalidCase == 1)
                order[0] = PoseLayerKind.Bow;
            else
                Array.Resize(ref order, order.Length - 1);

            SetOrder(order);
            LogAssert.Expect(LogType.Error, INVALID_ORDER_MESSAGE);
            CreatureBody body = Assemble();

            for (int frame = 0; frame < QUERY_COUNT; frame++)
                Drive(body, false);

            CollectionAssert.AreEqual(_defaultOrder, KindsOf(body));
            CollectionAssert.AreEqual(order, _species.LayerOrder);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void GroundedFlightOff_PreservesTheLastHeadAndUpperLegLocalTurns()
        {
            CreatureBody body = Assemble();

            for (int frame = 0; frame < WARMUP_FRAMES; frame++)
                Drive(body, false);

            Quaternion headBefore = body.Rig.BoneOf(CreatureBone.Head).localRotation;
            Quaternion leftBefore = body.Rig.BoneOf(CreatureBone.LeftUpperLeg).localRotation;
            Quaternion rightBefore = body.Rig.BoneOf(CreatureBone.RightUpperLeg).localRotation;
            body.Root.transform.position = StartRoot(false);
            body.IsFlightRequested = false;

            for (int frame = 0; frame < WARMUP_FRAMES; frame++)
            {
                Drive(body, true);
                AssertRotation(headBefore, body.Rig.BoneOf(CreatureBone.Head).localRotation);
                AssertRotation(leftBefore, body.Rig.BoneOf(CreatureBone.LeftUpperLeg).localRotation);
                AssertRotation(rightBefore, body.Rig.BoneOf(CreatureBone.RightUpperLeg).localRotation);
            }

            Assert.AreEqual(0f, body.FlyingStagger.Weight);
        }

        [Test]
        public void RepeatedGroundSupports_ReturnEveryLeafFootToItsLocalRestInFlight()
        {
            CreatureBody body = Assemble(false);

            for (int landing = 0; landing < LANDING_COUNT; landing++)
            {
                body.Root.transform.position = StartRoot(false);
                body.IsFlightRequested = false;

                for (int frame = 0; frame < SETTLE_FRAMES; frame++)
                    Drive(body, true, true);

                Assert.Greater(body.FlyingStagger.GroundWeight, SETTLED_WEIGHT);
                AssertGroundContacts(body);
                body.Root.transform.position = StartRoot(true);
                body.IsFlightRequested = true;

                for (int frame = 0; frame < TAKEOFF_FRAMES; frame++)
                {
                    Drive(body, false);
                    AssertLeafFeetAtRest(body);
                }
            }
        }

        [Test]
        public void LandingAndInterruptedTakeoff_KeepTheWholePoseAboveTheRememberedFloor()
        {
            CreatureBody body = Assemble();
            float floor = StartRoot(false).y;
            body.IsFlightRequested = false;

            for (int frame = 0; frame < WARMUP_FRAMES; frame++)
                Drive(body, false, true);

            body.Root.transform.position = StartRoot(false);

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
            {
                Drive(body, true, true);
                Assert.GreaterOrEqual(LowestPartOf(body), floor - POSITION_TOLERANCE);
            }

            AssertGroundContacts(body);
            body.IsFlightRequested = true;
            body.Root.transform.position += Vector3.up * TAKEOFF_LIFT_PER_FRAME;
            Drive(body, true);
            Assert.GreaterOrEqual(LowestPartOf(body), floor - POSITION_TOLERANCE);

            for (int frame = 0; frame < TAKEOFF_FRAMES; frame++)
            {
                body.Root.transform.position += Vector3.up * TAKEOFF_LIFT_PER_FRAME;
                bool staggered = frame >= REINTERRUPT_FRAME;
                body.IsFlightRequested = staggered == false;
                Drive(body, false, staggered);
                Assert.GreaterOrEqual(LowestPartOf(body), floor - POSITION_TOLERANCE);
                AssertLeafFeetAtRest(body);
            }
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void DeathReset_IsIdempotentAndDoesNotAdvanceTheFrozenMotionClocks(bool grounded, bool swimming)
        {
            CreatureBody body = Assemble(grounded == false);
            body.IsFlightRequested = false;

            for (int frame = 0; frame < WARMUP_FRAMES; frame++)
                Drive(body, grounded, true);

            if (swimming)
            {
                Drive(body, false, true, true);
                Assert.Greater(body.Swim.Weight, 0f);
                Assert.Less(body.Swim.Weight, BoneTarget.FULL_WEIGHT);
            }

            Assert.Greater(body.FlyingStagger.Weight, 0f);
            Assert.Greater(body.HeadStagger.Weight, 0f);
            Dictionary<string, float> before = CaptureMotionFloats(body, false);
            Vector3 rootPosition = body.Root.transform.position;
            Quaternion rootRotation = body.Root.transform.rotation;

            body.ResetStaggerPose();

            Assert.AreEqual(0f, body.FlyingStagger.Weight);
            Assert.AreEqual(0f, body.FlyingStagger.GroundWeight);
            Assert.AreEqual(0f, body.HeadStagger.Weight);
            AssertMotionFloats(before, body, false);
            Assert.AreEqual(rootPosition, body.Root.transform.position);
            Assert.AreEqual(rootRotation, body.Root.transform.rotation);
            AssertLeafFeetAtRest(body);
            TransformPose[] once = Capture(body);
            body.ResetStaggerPose();

            AssertPoses(once, Capture(body));
            AssertMotionFloats(before, body, false);
        }

        private CreatureBody Assemble(bool airborne = true)
        {
            Scene previous = (Scene)_getTarget.Invoke(null, null);

            try
            {
                _setTarget.Invoke(null, new object[] { _preview });
                CreatureBody body = new CreatureAssembler(null, _objects,
                    bonePlacementDependency: _testComposition.Get<BonePlacement>(),
                    creatureLayerOrderFactoryDependency: _creatureLayerOrderFactory,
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
                ).Assemble(_species, StartRoot(airborne), Quaternion.Euler(0f, INITIAL_YAW, 0f));
                _bodies.Add(body);
                body.IsFlightRequested = true;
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

        private void Drive(CreatureBody body, bool grounded, bool staggered = false, bool swimming = false, float seconds = FRAME_SECONDS)
        {
            PoseClock clock = new PoseClock(0u, 0f, seconds, 0f);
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

        private Vector3 StartRoot(bool airborne)
        {
            Vector3 root = new GroundPositionFinder().At(0.5f, 0.5f);
            root.y += airborne ? AIR_HEIGHT : 0f;

            return root;
        }

        private TransformPose[] Capture(CreatureBody body)
        {
            Transform[] transforms = body.Root.GetComponentsInChildren<Transform>();
            TransformPose[] poses = new TransformPose[transforms.Length];

            for (int index = 0; index < poses.Length; index++)
                poses[index] = new TransformPose(transforms[index]);

            return poses;
        }

        private Dictionary<string, float> CaptureMotionFloats(CreatureBody body, bool includesResetMotions = true)
        {
            Dictionary<string, float> values = new Dictionary<string, float>
            {
                { nameof(body.BreathSeconds), body.BreathSeconds },
                { nameof(body.WaveWeight), body.WaveWeight },
                { nameof(body.Feet.GaitPhase), body.Feet.GaitPhase }
            };
            List<object> motions = new List<object> { body.Flight, body.Wings, body.Idle, body.Swim };

            if (includesResetMotions)
            {
                motions.Add(body.FlyingStagger);
                motions.Add(body.HeadStagger);
            }

            foreach (object motion in motions)
            {
                FieldInfo[] fields = motion.GetType().GetFields(_motionFieldFlags);

                foreach (FieldInfo field in fields)
                {
                    if (field.FieldType != typeof(float))
                        continue;

                    string key = motion.GetType().FullName + "." + field.Name;
                    values.Add(key, (float)field.GetValue(motion));
                }
            }

            return values;
        }

        private void AssertMotionFloats(Dictionary<string, float> expected, CreatureBody body, bool includesResetMotions = true)
        {
            Dictionary<string, float> actual = CaptureMotionFloats(body, includesResetMotions);
            Assert.AreEqual(expected.Count, actual.Count);

            foreach (KeyValuePair<string, float> value in expected)
                Assert.AreEqual(value.Value, actual[value.Key], value.Key);
        }

        private void AssertSameFeet(CreatureBody expected, CreatureBody actual)
        {
            Assert.AreEqual(expected.Feet.Mode, actual.Feet.Mode);
            Assert.AreEqual(expected.Feet.BodyVelocity, actual.Feet.BodyVelocity);

            for (int leg = 0; leg < expected.Feet.LegCount; leg++)
            {
                Assert.AreEqual(expected.Feet.FootOf(leg), actual.Feet.FootOf(leg));
                Assert.AreEqual(expected.Feet.FootHomeOf(leg), actual.Feet.FootHomeOf(leg));
                Assert.AreEqual(expected.Feet.FootYawOf(leg), actual.Feet.FootYawOf(leg));
                Assert.AreEqual(expected.Feet.FootPitchOf(leg), actual.Feet.FootPitchOf(leg));
                Assert.AreEqual(expected.Feet.IsPlanted(leg), actual.Feet.IsPlanted(leg));
            }

            for (int pair = 0; pair < expected.Feet.PairCount; pair++)
            {
                Assert.AreEqual(expected.Feet.HipOf(pair), actual.Feet.HipOf(pair));
                Assert.AreEqual(expected.Feet.IsPairHopping(pair), actual.Feet.IsPairHopping(pair));
            }
        }

        private void AssertLeafFeetAtRest(CreatureBody body)
        {
            foreach (CreatureBone bone in body.FootBones)
            {
                Transform foot = body.Rig.BoneOf(bone);
                AssertPoint(body.Rig.RestLocalPositionOf(bone), foot.localPosition);
                AssertRotation(body.Rig.RestLocalRotationOf(bone), foot.localRotation);
            }
        }

        private void AssertGroundContacts(CreatureBody body)
        {
            float floor = StartRoot(false).y;
            Assert.AreEqual(floor, LowestPartOf(body, body.Rig.BoneOf(CreatureBone.LeftWingTip)), POSITION_TOLERANCE);
            Assert.AreEqual(floor, LowestPartOf(body, body.Rig.BoneOf(CreatureBone.RightWingTip)), POSITION_TOLERANCE);

            foreach (CreatureBone bone in body.FootBones)
                Assert.AreEqual(floor, LowestPartOf(body, body.Rig.BoneOf(bone)), POSITION_TOLERANCE);
        }

        private float LowestPartOf(CreatureBody body, Transform below = null)
        {
            float lowest = float.MaxValue;

            foreach (MeshRenderer renderer in body.Renderers)
            {
                bool isVisible = renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy;
                bool isIncluded = isVisible && (below == null || renderer.transform.IsChildOf(below));

                if (isIncluded)
                    lowest = Mathf.Min(lowest, renderer.bounds.min.y);
            }

            Assert.AreNotEqual(float.MaxValue, lowest);

            return lowest;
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
            double dot = (double)expected.x * actual.x + (double)expected.y * actual.y + (double)expected.z * actual.z + (double)expected.w * actual.w;
            double expectedLength = (double)expected.x * expected.x + (double)expected.y * expected.y + (double)expected.z * expected.z + (double)expected.w * expected.w;
            double actualLength = (double)actual.x * actual.x + (double)actual.y * actual.y + (double)actual.z * actual.z + (double)actual.w * actual.w;
            double cosine = Math.Min(1d, Math.Abs(dot) / Math.Sqrt(expectedLength * actualLength));
            double degrees = 2d * Math.Acos(cosine) * 180d / Math.PI;
            Assert.LessOrEqual(degrees, ROTATION_TOLERANCE);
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
