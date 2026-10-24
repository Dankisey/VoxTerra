using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.Infrastructure;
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

namespace _Project.Code.Tests.Creatures
{
    [TestFixture]
    public sealed class FlyingCreatureStaggerPoseTests
    {
        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Winged/Winged.asset";
        private const string ORDER_PROPERTY = "_layerOrder";
        private const float FRAME_SECONDS = 1f / 60f;
        private const float FLIGHT_HEIGHT = 4f;
        private const int SETTLE_FRAMES = 120;
        private const int OBSERVE_FRAMES = 240;
        private const int WARMUP_FRAMES = 5;
        private const float POSITION_TOLERANCE = 0.0002f;
        private const float ANGLE_TOLERANCE = 0.1f;
        private const float FOLDED_SHARE = 0.99f;
        private const float OPEN_SHARE = 0.01f;

        private readonly BindingFlags _sceneMethodFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly MethodInfo _setTarget;
        private readonly MethodInfo _getTarget;
        private readonly MethodInfo _clearTarget;
        private readonly List<GameObject> _created = new List<GameObject>();
        private readonly List<CreatureBody> _bodies = new List<CreatureBody>();
        private readonly StaggerHeadSettings _headSettings = new StaggerHeadSettings();

        private Scene _preview;
        private SceneState[] _scenes;
        private CreatureSpecies _source;
        private CreatureSpecies _species;
        private string _sourceBefore;
        private bool _sourceWasDirty;
        private GameObjectFactory _objects;
        private MovementTestWorld _world;
        private readonly CreatureLayerOrderFactory _creatureLayerOrderFactory;
        private readonly CreaturePoser _creaturePoser;
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public FlyingCreatureStaggerPoseTests()
        {
            _setTarget = typeof(EditorSceneManager).GetMethod("SetTargetSceneForNewGameObjects", _sceneMethodFlags, null, new[] { typeof(Scene) }, null);
            _getTarget = typeof(EditorSceneManager).GetMethod("GetTargetSceneForNewGameObjects", _sceneMethodFlags);
            _clearTarget = typeof(EditorSceneManager).GetMethod("ClearTargetSceneForNewGameObjects", _sceneMethodFlags);
            _creatureLayerOrderFactory = _testComposition.Get<CreatureLayerOrderFactory>();
            _creaturePoser = _testComposition.Get<CreaturePoser>();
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

            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            _source = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);
            Assert.That(_source, Is.Not.Null);
            _sourceBefore = EditorJsonUtility.ToJson(_source);
            _sourceWasDirty = EditorUtility.IsDirty(_source);
            _species = Object.Instantiate(_source);
            SetDefaultOrder();
            _preview = EditorSceneManager.NewPreviewScene();
            _world = new MovementTestWorld();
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
            Object.DestroyImmediate(_species);
            Assert.AreEqual(_sourceBefore, EditorJsonUtility.ToJson(_source));
            Assert.AreEqual(_sourceWasDirty, EditorUtility.IsDirty(_source));

            foreach (SceneState scene in _scenes)
                scene.AssertUnchanged();
        }

        [Test]
        public void AirborneStagger_StopsTheBeatImmediatelyAndFoldsBothWingsGradually()
        {
            CreatureBody body = Assemble(true);
            PoseFrames(body, false, false, WARMUP_FRAMES);
            float phase = body.Wings.Phase;
            Quaternion leftBefore = body.Rig.BoneOf(CreatureBone.LeftWingUpper).localRotation;
            Quaternion rightBefore = body.Rig.BoneOf(CreatureBone.RightWingUpper).localRotation;
            Vector3 networkPosition = body.Root.transform.parent.position;

            PoseFrames(body, false, true, 1);

            Assert.That(body.Wings.Phase, Is.EqualTo(phase));
            Assert.That(body.Wings.FoldWeight, Is.GreaterThan(0f).And.LessThan(FOLDED_SHARE));
            PoseFrames(body, false, true, SETTLE_FRAMES);

            Assert.That(body.Wings.Phase, Is.EqualTo(phase));
            Assert.That(body.Wings.FoldWeight, Is.GreaterThan(FOLDED_SHARE));
            Assert.That(Quaternion.Angle(leftBefore, body.Rig.BoneOf(CreatureBone.LeftWingUpper).localRotation), Is.GreaterThan(ANGLE_TOLERANCE));
            Assert.That(Quaternion.Angle(rightBefore, body.Rig.BoneOf(CreatureBone.RightWingUpper).localRotation), Is.GreaterThan(ANGLE_TOLERANCE));
            Assert.That(Vector3.Distance(networkPosition, body.Root.transform.parent.position), Is.LessThan(POSITION_TOLERANCE));
            Assert.That(body.Root.transform.localPosition, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void LandingStagger_LowersTheBodyWithoutBuryingItsPartsAndKeepsTheHeadMoving()
        {
            CreatureBody body = Assemble(false);
            PoseFrames(body, true, true, SETTLE_FRAMES);
            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            Transform head = body.Rig.BoneOf(CreatureBone.Head);
            float restHeight = body.Rig.RestPositionOf(body.Rig.Definition.RootBone).y;
            Vector3 networkPosition = body.Root.transform.parent.position;
            Quaternion headAtStart = head.localRotation;
            float largestHeadTurn = 0f;

            for (int frame = 0; frame < OBSERVE_FRAMES; frame++)
            {
                PoseFrames(body, true, true, 1);
                float hipHeight = body.Root.transform.InverseTransformPoint(hips.position).y;
                largestHeadTurn = Mathf.Max(largestHeadTurn, Quaternion.Angle(headAtStart, head.localRotation));

                Assert.That(hipHeight, Is.LessThan(restHeight));
                AssertGroundContacts(body, networkPosition.y);
                Assert.That(LowestPartOf(body), Is.GreaterThanOrEqualTo(networkPosition.y - POSITION_TOLERANCE));
                Assert.That(Vector3.Distance(networkPosition, body.Root.transform.parent.position), Is.LessThan(POSITION_TOLERANCE));
            }

            Assert.That(body.HeadStagger.Weight, Is.EqualTo(1f));
            Assert.That(largestHeadTurn, Is.GreaterThan(ANGLE_TOLERANCE));
            Assert.That(body.Root.transform.localPosition, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void GroundedWingSupports_StayOutsideTheBodyWithElbowsUpAndUnchangedBoneLengths()
        {
            const int OBSERVATIONS = 12;
            const int FRAMES_BETWEEN_OBSERVATIONS = 20;
            CreatureBody body = Assemble(false);
            Dictionary<CreatureBone, Vector3> offsets = LimbOffsetsOf(body);
            PoseFrames(body, true, true, SETTLE_FRAMES);

            for (int observation = 0; observation < OBSERVATIONS; observation++)
            {
                PoseFrames(body, true, true, FRAMES_BETWEEN_OBSERVATIONS);
                AssertWingOnItsSide(body, CreatureBone.LeftWingUpper, CreatureBone.LeftWingLower, CreatureBone.LeftWingTip, false);
                AssertWingOnItsSide(body, CreatureBone.RightWingUpper, CreatureBone.RightWingLower, CreatureBone.RightWingTip, true);
                AssertGroundContacts(body, body.Root.transform.parent.position.y);

                foreach (CreatureLimb wing in body.Rig.Definition.Limbs)
                {
                    if (wing.Kind == CreatureLimbKind.Wing)
                    {
                        foreach (CreatureBone bone in wing.Bones)
                            Assert.That(Vector3.Distance(offsets[bone], body.Rig.BoneOf(bone).localPosition), Is.LessThan(POSITION_TOLERANCE));
                    }
                }
            }
        }

        [Test]
        public void RepeatedLandings_RestoreTheOriginalFootOffsetsBeforeFlight()
        {
            const int LANDINGS = 3;
            CreatureBody body = Assemble(false);
            Dictionary<CreatureBone, Vector3> offsets = LimbOffsetsOf(body);
            Dictionary<CreatureBone, Quaternion> footRotations = new Dictionary<CreatureBone, Quaternion>();

            foreach (CreatureBone foot in body.FootBones)
                footRotations.Add(foot, body.Rig.BoneOf(foot).localRotation);

            for (int landing = 0; landing < LANDINGS; landing++)
            {
                PoseFrames(body, true, true, SETTLE_FRAMES);
                AssertGroundContacts(body, body.Root.transform.parent.position.y);
                PoseFrames(body, false, false, SETTLE_FRAMES);

                foreach (CreatureBone foot in body.FootBones)
                {
                    Transform bone = body.Rig.BoneOf(foot);
                    Assert.That(Vector3.Distance(offsets[foot], bone.localPosition), Is.LessThan(POSITION_TOLERANCE));
                    Assert.That(Quaternion.Angle(footRotations[foot], bone.localRotation), Is.LessThan(ANGLE_TOLERANCE));
                }

                Assert.That(body.FlyingStagger.Weight, Is.EqualTo(0f));
                Assert.That(body.FlyingStagger.GroundWeight, Is.EqualTo(0f));
                Assert.That(body.Root.transform.localPosition, Is.EqualTo(Vector3.zero));
            }
        }

        [Test]
        public void LandingAndInterruptedTakeoff_KeepPartsAboveGroundAndRestoreAirborneFootOffsets()
        {
            const int LANDINGS = 3;
            const int AIRBORNE_FRAMES = 24;
            const int REINTERRUPT_FRAME = 3;
            const float LIFT_PER_FRAME = 0.013f;
            CreatureBody body = Assemble(true);
            Dictionary<CreatureBone, Vector3> offsets = LimbOffsetsOf(body);
            Transform networkRoot = body.Root.transform.parent;
            float floor = MovementTestWorld.GROUND_HEIGHT;

            for (int landing = 0; landing < LANDINGS; landing++)
            {
                PoseFrames(body, false, true, SETTLE_FRAMES);
                networkRoot.position = new Vector3(networkRoot.position.x, floor, networkRoot.position.z);

                for (int frame = 0; frame < SETTLE_FRAMES; frame++)
                {
                    PoseFrames(body, true, true, 1);
                    Assert.That(LowestPartOf(body), Is.GreaterThanOrEqualTo(floor - POSITION_TOLERANCE));
                }

                AssertGroundContacts(body, floor);
                networkRoot.position += Vector3.up * LIFT_PER_FRAME;
                PoseFrames(body, true, false, 1);
                Assert.That(LowestPartOf(body), Is.GreaterThanOrEqualTo(floor - POSITION_TOLERANCE));

                for (int frame = 0; frame < AIRBORNE_FRAMES; frame++)
                {
                    networkRoot.position += Vector3.up * LIFT_PER_FRAME;
                    bool isStaggered = frame >= REINTERRUPT_FRAME;
                    PoseFrames(body, false, isStaggered, 1);
                    Assert.That(LowestPartOf(body), Is.GreaterThanOrEqualTo(floor - POSITION_TOLERANCE));

                    foreach (CreatureBone foot in body.FootBones)
                    {
                        Vector3 offset = body.Rig.BoneOf(foot).localPosition;
                        Assert.That(Vector3.Distance(offsets[foot], offset), Is.LessThan(POSITION_TOLERANCE));
                    }
                }

                Assert.That(body.Root.transform.localPosition, Is.EqualTo(Vector3.zero));
            }

            PoseFrames(body, false, false, SETTLE_FRAMES);
            Assert.That(body.FlyingStagger.Weight, Is.EqualTo(0f));
            Assert.That(body.FlyingStagger.GroundWeight, Is.EqualTo(0f));
        }

        [Test]
        public void StaggerExpiry_StartsOpeningOnTheLastGroundedFrameAndReturnsToOrdinaryFlight()
        {
            CreatureBody body = Assemble(false);
            PoseFrames(body, true, true, SETTLE_FRAMES);
            float stoppedPhase = body.Wings.Phase;
            body.IsFlightRequested = true;
            _creaturePoser.Pose(body, true, FRAME_SECONDS, _world, false, _headSettings);

            Assert.That(body.Wings.Phase, Is.Not.EqualTo(stoppedPhase));
            Assert.That(body.Wings.FoldWeight, Is.LessThan(FOLDED_SHARE));
            Assert.That(body.FlyingStagger.Weight, Is.GreaterThan(0f).And.LessThan(1f));
            body.Root.transform.parent.position += Vector3.up * FLIGHT_HEIGHT;
            PoseFrames(body, false, false, SETTLE_FRAMES);

            Assert.That(body.Wings.FoldWeight, Is.LessThan(OPEN_SHARE));
            Assert.That(body.FlyingStagger.Weight, Is.EqualTo(0f));
            Assert.That(body.HeadStagger.Weight, Is.EqualTo(0f));
            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            Vector3 basePosition = hips.localPosition;
            Quaternion baseRotation = hips.localRotation;
            _creaturePoser.Pose(body, false, 0f, _world, false, _headSettings);

            Assert.That(Vector3.Distance(basePosition, hips.localPosition), Is.LessThan(POSITION_TOLERANCE));
            Assert.That(Quaternion.Angle(baseRotation, hips.localRotation), Is.LessThan(ANGLE_TOLERANCE));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Composition_RebuildsTheStaggerAndGroundClearanceWithoutAccumulation(bool isGrounded)
        {
            CreatureBody body = Assemble(isGrounded == false);
            PoseFrames(body, isGrounded, false, WARMUP_FRAMES);
            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            Vector3 basePosition = hips.localPosition;
            Quaternion baseRotation = hips.localRotation;
            SavedPoseLayer lower = new SavedPoseLayer(body.Rig);
            IPoseLayer[] lowerLayers = { lower };
            IPoseLayer[] staggerLayers =
            {
                lower,
                LayerOf(body, PoseLayerKind.FlyingStagger),
                LayerOf(body, PoseLayerKind.GroundClearance)
            };
            PoseFrame frameData = new PoseFrame(body.Rig, _world, default(PoseClock), movementStepDependency: _testComposition.Get<MovementStep>());
            PoseComposer composer = new PoseComposer(boneBlenderDependency: _testComposition.Get<BoneBlender>());
            body.FlyingStagger.Advance(true, isGrounded, _species.FlyingStagger.FadeInSeconds, _species.FlyingStagger);

            for (int frame = 0; frame < OBSERVE_FRAMES; frame++)
            {
                composer.Compose(staggerLayers, frameData);
                Assert.That(Quaternion.Angle(baseRotation, hips.localRotation), Is.GreaterThan(ANGLE_TOLERANCE));

                composer.Compose(lowerLayers, frameData);
                composer.Compose(lowerLayers, frameData);

                Assert.That(Vector3.Distance(basePosition, hips.localPosition), Is.LessThan(POSITION_TOLERANCE));
                Assert.That(Quaternion.Angle(baseRotation, hips.localRotation), Is.LessThan(ANGLE_TOLERANCE));
                lower.AssertRestored(body.Rig);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DeathReset_RemovesTheWholeLivingStaggerPoseBeforeTheExistingSideFall(bool isGrounded)
        {
            CreatureBody body = Assemble(isGrounded == false);
            PoseFrames(body, isGrounded, false, WARMUP_FRAMES);
            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            Transform head = body.Rig.BoneOf(CreatureBone.Head);
            Vector3 basePosition = hips.localPosition;
            Quaternion baseRotation = hips.localRotation;
            Quaternion baseHead = head.localRotation;
            Dictionary<CreatureBone, Vector3> limbPositions = LimbOffsetsOf(body);
            Dictionary<CreatureBone, Quaternion> limbRotations = new Dictionary<CreatureBone, Quaternion>();

            foreach (CreatureBone bone in limbPositions.Keys)
                limbRotations.Add(bone, body.Rig.BoneOf(bone).localRotation);

            SavedPoseLayer lower = new SavedPoseLayer(body.Rig);
            IPoseLayer[] layers =
            {
                lower,
                LayerOf(body, PoseLayerKind.FlyingStagger),
                LayerOf(body, PoseLayerKind.StaggerHead),
                LayerOf(body, PoseLayerKind.GroundClearance),
                LayerOf(body, PoseLayerKind.GroundSupport)
            };
            float settleSeconds = Mathf.Max(_species.FlyingStagger.FadeInSeconds, _species.FlyingStagger.GroundSettleSeconds);
            body.IsFlightRequested = false;
            body.FlyingStagger.Advance(true, isGrounded, settleSeconds, _species.FlyingStagger);
            body.HeadStagger.Advance(true, _headSettings.FadeInSeconds, _headSettings);
            PoseFrame frameData = new PoseFrame(body.Rig, _world, default(PoseClock), movementStepDependency: _testComposition.Get<MovementStep>());
            new PoseComposer(boneBlenderDependency: _testComposition.Get<BoneBlender>()).Compose(layers, frameData);

            if (isGrounded)
                AssertGroundContacts(body, body.Root.transform.parent.position.y);

            body.ResetStaggerPose();
            body.ResetStaggerPose();

            Assert.That(body.FlyingStagger.Weight, Is.EqualTo(0f));
            Assert.That(body.FlyingStagger.GroundWeight, Is.EqualTo(0f));
            Assert.That(body.HeadStagger.Weight, Is.EqualTo(0f));
            Assert.That(Vector3.Distance(basePosition, hips.localPosition), Is.LessThan(POSITION_TOLERANCE));
            Assert.That(Quaternion.Angle(baseRotation, hips.localRotation), Is.LessThan(ANGLE_TOLERANCE));
            Assert.That(Quaternion.Angle(baseHead, head.localRotation), Is.LessThan(ANGLE_TOLERANCE));

            foreach (CreatureBone bone in limbPositions.Keys)
            {
                Transform limb = body.Rig.BoneOf(bone);
                Assert.That(Vector3.Distance(limbPositions[bone], limb.localPosition), Is.LessThan(POSITION_TOLERANCE));
                Assert.That(Quaternion.Angle(limbRotations[bone], limb.localRotation), Is.LessThan(ANGLE_TOLERANCE));
            }
        }

        private CreatureBody Assemble(bool isAirborne)
        {
            Scene previous = (Scene)_getTarget.Invoke(null, null);

            try
            {
                _setTarget.Invoke(null, new object[] { _preview });
                Vector3 feet = new Vector3(0f, MovementTestWorld.GROUND_HEIGHT + (isAirborne ? FLIGHT_HEIGHT : 0f), 0f);
                GameObject networkRoot = new GameObject("Flying stagger network root");
                _created.Add(networkRoot);
                networkRoot.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, 35f, 0f));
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
                ).Assemble(_species, feet, networkRoot.transform.rotation);
                _bodies.Add(body);
                body.Root.transform.SetParent(networkRoot.transform, false);
                body.Root.transform.localPosition = Vector3.zero;
                body.Root.transform.localRotation = Quaternion.identity;
                body.IsFlightRequested = true;
                Assert.That(body.HasWings, Is.True);
                Assert.AreEqual(_preview, networkRoot.scene);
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

        private void PoseFrames(CreatureBody body, bool isGrounded, bool isStaggered, int frames)
        {
            body.IsFlightRequested = isStaggered == false;

            for (int frame = 0; frame < frames; frame++)
                _creaturePoser.Pose(body, isGrounded, FRAME_SECONDS, _world, isStaggered, _headSettings);
        }

        private void SetDefaultOrder()
        {
            PoseLayerKind[] order = _creatureLayerOrderFactory.DefaultWingLayerOrder();
            SerializedObject serialized = new SerializedObject(_species);
            SerializedProperty property = serialized.FindProperty(ORDER_PROPERTY);
            property.arraySize = order.Length;

            for (int index = 0; index < order.Length; index++)
                property.GetArrayElementAtIndex(index).intValue = (int)order[index];

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private IPoseLayer LayerOf(CreatureBody body, PoseLayerKind kind)
        {
            foreach (IPoseLayer layer in body.Pose.Layers)
            {
                if (layer.Kind == kind)
                    return layer;
            }

            Assert.Fail("Missing pose layer: " + kind);

            return null;
        }

        private Dictionary<CreatureBone, Vector3> LimbOffsetsOf(CreatureBody body)
        {
            Dictionary<CreatureBone, Vector3> offsets = new Dictionary<CreatureBone, Vector3>();

            foreach (CreatureLimb limb in body.Rig.Definition.Limbs)
            {
                foreach (CreatureBone bone in limb.Bones)
                    offsets[bone] = body.Rig.BoneOf(bone).localPosition;
            }

            return offsets;
        }

        private void AssertGroundContacts(CreatureBody body, float floor)
        {
            Assert.That(LowestPartBelow(body, CreatureBone.LeftWingTip), Is.EqualTo(floor).Within(POSITION_TOLERANCE));
            Assert.That(LowestPartBelow(body, CreatureBone.RightWingTip), Is.EqualTo(floor).Within(POSITION_TOLERANCE));

            foreach (CreatureBone foot in body.FootBones)
                Assert.That(LowestPartBelow(body, foot), Is.EqualTo(floor).Within(POSITION_TOLERANCE));
        }

        private float LowestPartBelow(CreatureBody body, CreatureBone bone)
        {
            Transform anchor = body.Rig.BoneOf(bone);
            float lowest = float.MaxValue;

            foreach (MeshRenderer renderer in body.Renderers)
            {
                if (renderer.transform.IsChildOf(anchor))
                    lowest = Mathf.Min(lowest, renderer.bounds.min.y);
            }

            Assert.That(lowest, Is.Not.EqualTo(float.MaxValue));

            return lowest;
        }

        private void AssertWingOnItsSide(CreatureBody body, CreatureBone shoulderBone, CreatureBone elbowBone, CreatureBone wristBone, bool isRight)
        {
            const float CENTER_CLEARANCE = 0.2f;
            Transform shoulder = body.Rig.BoneOf(shoulderBone);
            Transform elbow = body.Rig.BoneOf(elbowBone);
            Transform wrist = body.Rig.BoneOf(wristBone);
            float side = isRight ? 1f : -1f;
            float wristSide = body.Root.transform.InverseTransformPoint(wrist.position).x * side;

            Assert.That(elbow.position.y, Is.GreaterThan(shoulder.position.y));
            Assert.That(elbow.position.y, Is.GreaterThan(wrist.position.y));
            Assert.That(wristSide, Is.EqualTo(body.Species.FlyingStagger.GroundWristHalfSpan).Within(POSITION_TOLERANCE));

            foreach (MeshRenderer renderer in body.Renderers)
            {
                if (renderer.transform.IsChildOf(elbow) == false)
                    continue;

                Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;

                foreach (Vector3 vertex in mesh.vertices)
                {
                    Vector3 local = body.Root.transform.InverseTransformPoint(renderer.transform.TransformPoint(vertex));
                    Assert.That(local.x * side, Is.GreaterThan(CENTER_CLEARANCE));
                    Assert.That(renderer.transform.TransformPoint(vertex).y, Is.GreaterThanOrEqualTo(body.Root.transform.parent.position.y - POSITION_TOLERANCE));
                }
            }
        }

        private float LowestPartOf(CreatureBody body)
        {
            float lowest = float.MaxValue;

            foreach (MeshRenderer renderer in body.Renderers)
                lowest = Mathf.Min(lowest, renderer.bounds.min.y);

            return lowest;
        }

        private sealed class SavedPoseLayer : IPoseLayer
        {
            private readonly IReadOnlyList<CreatureBone> _bones;
            private readonly BoneTarget[] _targets;

            public SavedPoseLayer(CreatureRigView rig)
            {
                _bones = rig.PoseBoneOrder;
                _targets = new BoneTarget[_bones.Count];

                for (int index = 0; index < _bones.Count; index++)
                {
                    Transform bone = rig.BoneOf(_bones[index]);
                    _targets[index] = new BoneTarget(bone.localPosition, true, bone.localRotation, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true);
                }
            }

            public PoseLayerKind Kind => PoseLayerKind.BodyMotion;

            public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
            {
                target = default(BoneTarget);

                for (int index = 0; index < _bones.Count; index++)
                {
                    if (_bones[index] != bone)
                        continue;

                    target = _targets[index];

                    return true;
                }

                return false;
            }

            public void AssertRestored(CreatureRigView rig)
            {
                for (int index = 0; index < _bones.Count; index++)
                {
                    Transform bone = rig.BoneOf(_bones[index]);
                    Assert.That(Vector3.Distance(_targets[index].Position, bone.localPosition), Is.LessThan(POSITION_TOLERANCE));
                    Assert.That(Quaternion.Angle(_targets[index].Rotation, bone.localRotation), Is.LessThan(ANGLE_TOLERANCE));
                }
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
