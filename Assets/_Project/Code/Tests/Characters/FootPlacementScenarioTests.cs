using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Tests.Infrastructure;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class FootPlacementScenarioTests
    {
        private const bool IS_OUT_OF_STANCE = false;
        private const float FRAME_SECONDS = 1f / 60f;
        private const float ANKLE_HEIGHT = 0.125f;
        private const float HIP_HEIGHT = 0.5f;
        private const float SHOULDER_HEIGHT = 1.125f;
        private const float SHOULDER_HALF_WIDTH = 0.15625f;
        private const float ARM_REST_LENGTH = 0.5f;
        private const float AIR_HEIGHT = 0.3f;
        private const float START_X = 0.5f;
        private const float START_Z = 1.7f;
        private const float TELEPORT_DISTANCE = 4f;
        private const float RUN_SPEED = 6f;
        private const float TURN_DEGREES = 120f;
        private const float PARENT_TURN_DEGREES = 75f;
        private const float REST_TURN_DEGREES = 35f;
        private const float POSITION_TOLERANCE = 0.00001f;
        private const float ROTATION_TOLERANCE = 0.001f;
        private const int LEDGE_Z = 3;
        private const int LEDGE_END_Z = 15;
        private const int LEDGE_HALF_WIDTH = 4;
        private const int SETTLE_FRAMES = 120;
        private const int COMPARED_FRAMES = 240;
        private const int AIR_START_FRAME = 90;
        private const int AIR_END_FRAME = 120;
        private const int STOP_FRAME = 180;
        private const int TURN_FRAME = 195;
        private const int REPEATED_QUERIES = 4;
        private const int LEFT = 0;
        private const int RIGHT = 1;
        private const int FIRST_PAIR = 0;

        private readonly float3 _forward = new float3(0f, 0f, 1f);
        private readonly CreatureBone[] _footBones = { CreatureBone.LeftFoot, CreatureBone.RightFoot };
        private readonly List<GameObject> _roots = new List<GameObject>();

        private MovementTestWorld _world;
        private CharacterAnimationSettings _settings;
        private CharacterProportions _body;
        private FootPlacement _feet;
        private Scene _scene;
        private bool _hasScene;
        private readonly CharacterAnimationSettingsFactory _characterAnimationSettingsFactory;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly BonePlacement _bonePlacement = new BonePlacement();
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public FootPlacementScenarioTests()
        {
            _characterAnimationSettingsFactory = _testComposition.Get<CharacterAnimationSettingsFactory>();
            _characterProportionCalculator = _testComposition.Get<CharacterProportionCalculator>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _settings = _characterAnimationSettingsFactory.CreateDefault();
            _body = _characterProportionCalculator.From(
                1f, ANKLE_HEIGHT, HIP_HEIGHT, SHOULDER_HEIGHT,
                SHOULDER_HALF_WIDTH, ARM_REST_LENGTH, _settings
            );
            _feet = new FootPlacement(footCadenceDependency: _testComposition.Get<FootCadence>(), footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(), footLegIndicesDependency: _testComposition.Get<FootLegIndices>(), footMotionDependency: _testComposition.Get<FootMotion>(), footMotionMathDependency: _testComposition.Get<FootMotionMath>(), footPairTargetsDependency: _testComposition.Get<FootPairTargets>(), footReachDependency: _testComposition.Get<FootReach>(), footReachLimitDependency: _testComposition.Get<FootReachLimit>(), footStepperDependency: _testComposition.Get<FootStepper>(), footTurnRulesDependency: _testComposition.Get<FootTurnRules>(), movementStepDependency: _testComposition.Get<MovementStep>(), pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(), stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(), bonePlacementDependency: _bonePlacement, dodgePoseDependency: _dodgePose);
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = _roots.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(_roots[index]);

            _roots.Clear();

            if (_hasScene)
                EditorSceneManager.ClosePreviewScene(_scene);

            _hasScene = false;
            _world.Dispose();
            Object.DestroyImmediate(_settings.Legs);
            Object.DestroyImmediate(_settings.Arms);
            Object.DestroyImmediate(_settings.Body);
            Object.DestroyImmediate(_settings.Pose);
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void FirstAirInput_ResetsToGroundBeforeEnteringAirOnTheNextFrame()
        {
            float3 root = StartRoot() + new float3(0f, AIR_HEIGHT, 0f);

            Update(_feet, root, false);

            Assert.AreEqual(FootPlacementMode.Ground, _feet.Mode);
            Assert.IsFalse(_feet.IsAirborne);
            Assert.IsTrue(_feet.IsLeftPlanted && _feet.IsRightPlanted);

            Update(_feet, root, false);

            Assert.AreEqual(FootPlacementMode.Air, _feet.Mode);
            Assert.IsTrue(_feet.IsAirborne);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Teleport_ResetsTheScenarioAndPlantsBothFeet(bool isGrounded)
        {
            float3 root = StartRoot();
            Update(_feet, root, true);
            Update(_feet, root + new float3(0f, AIR_HEIGHT, 0f), false);
            Assert.AreEqual(FootPlacementMode.Air, _feet.Mode);

            root += new float3(TELEPORT_DISTANCE, 0f, 0f);
            Update(_feet, root, isGrounded);

            Assert.AreEqual(FootPlacementMode.Ground, _feet.Mode);
            Assert.IsFalse(_feet.IsAirborne);
            Assert.IsTrue(_feet.IsLeftPlanted && _feet.IsRightPlanted);
            Assert.AreEqual(_feet.LeftHome, _feet.LeftFoot);
            Assert.AreEqual(_feet.RightHome, _feet.RightFoot);
        }

        [Test]
        public void AirToGround_PlaysLandingUntilTheFeetHaveFinishedTheirTransfer()
        {
            float3 root = StartRoot();
            EnterAir(root);

            Update(_feet, root, true);

            Assert.AreEqual(FootPlacementMode.Landing, _feet.Mode);
            Assert.IsFalse(_feet.IsAirborne);
            Assert.IsTrue(_feet.IsStepping);

            for (int frame = 0; frame < SETTLE_FRAMES && _feet.Mode != FootPlacementMode.Ground; frame++)
                Update(_feet, root, true);

            Assert.AreEqual(FootPlacementMode.Ground, _feet.Mode);
            Assert.IsTrue(_feet.IsLeftPlanted && _feet.IsRightPlanted);
        }

        [Test]
        public void AirToFoundLedge_EntersStepUpWithoutPlayingLanding()
        {
            PlaceLedge();
            float3 root = StartRoot();
            EnterAir(root);

            UpdateStepUp(root + new float3(0f, AIR_HEIGHT, 0f));

            Assert.AreEqual(FootPlacementMode.StepUp, _feet.Mode);
            Assert.IsFalse(_feet.IsAirborne);
            Assert.IsTrue(_feet.IsStepping);
        }

        [TestCase(false, FootPlacementMode.Ground)]
        [TestCase(true, FootPlacementMode.Landing)]
        public void StepUpWithoutALedge_UsesTheOrdinaryGroundOrLandingScenario(bool wasAirborne, FootPlacementMode expected)
        {
            float3 root = StartRoot();

            if (wasAirborne)
                EnterAir(root);
            else
                Update(_feet, root, true);

            UpdateStepUp(root);

            Assert.AreEqual(expected, _feet.Mode);
            Assert.IsFalse(_feet.IsAirborne);
        }

        [Test]
        public void FinishedLedgeTransfer_KeepsStepUpWhileTheInputStillRequestsIt()
        {
            PlaceLedge();
            float3 root = StartRoot();
            Update(_feet, root, true);
            UpdateStepUp(root);

            for (int frame = 0; frame < SETTLE_FRAMES && (_feet.IsLeftPlanted == false || _feet.IsRightPlanted == false); frame++)
                UpdateStepUp(root);

            Assert.IsTrue(_feet.IsLeftPlanted && _feet.IsRightPlanted, "the test must finish both ledge transfers");
            Assert.AreEqual(FootPlacementMode.StepUp, _feet.Mode);

            UpdateStepUp(root);

            Assert.AreEqual(FootPlacementMode.StepUp, _feet.Mode);

            Update(_feet, root, true);

            Assert.AreEqual(FootPlacementMode.Ground, _feet.Mode);
        }

        [Test]
        public void LosingGroundDuringStepUp_EntersAirAndThenLanding()
        {
            PlaceLedge();
            float3 root = StartRoot();
            Update(_feet, root, true);
            UpdateStepUp(root);
            Assert.AreEqual(FootPlacementMode.StepUp, _feet.Mode);

            Update(_feet, root + new float3(0f, AIR_HEIGHT, 0f), false);

            Assert.AreEqual(FootPlacementMode.Air, _feet.Mode);
            Assert.IsTrue(_feet.IsAirborne);

            Update(_feet, root, true);

            Assert.AreEqual(FootPlacementMode.Landing, _feet.Mode);
        }

        [Test]
        public void StepperAdvance_TreatsAShownStepUpAsSupportBeforeUsingTheAirFlag()
        {
            const float STEP_RISE = 1f;
            const float STEP_TRAVEL = 0.2f;
            const int CATCH_UP_FRAMES = 60;
            const float NORMAL_SCALE = 1f;

            PlaceLedge();
            float3 root = StartRoot();
            Update(_feet, root, true);
            StepperLayer layer = new StepperLayer(_feet, _settings);
            StepUpSmoothing stepUp = new StepUpSmoothing(_testComposition.Get<FootMotionMath>());
            HumanoidPoseInput input = InputAt(root, false);
            float3 raised = root + new float3(0f, STEP_RISE, 0f) + _forward * STEP_TRAVEL;
            stepUp.Advance(root, true, NORMAL_SCALE, FRAME_SECONDS, _settings.Body);
            stepUp.Advance(raised, true, NORMAL_SCALE, FRAME_SECONDS, _settings.Body);

            layer.Advance(input, raised - new float3(0f, stepUp.Drop, 0f), quaternion.identity, IS_OUT_OF_STANCE, _body, _world, stepUp);

            Assert.AreEqual(FootPlacementMode.StepUp, _feet.Mode);
            Assert.IsFalse(_feet.IsAirborne);

            for (int frame = 0; frame < CATCH_UP_FRAMES; frame++)
                stepUp.Advance(raised, true, NORMAL_SCALE, FRAME_SECONDS, _settings.Body);

            layer.Advance(input, raised, quaternion.identity, IS_OUT_OF_STANCE, _body, _world, stepUp);

            Assert.AreEqual(FootPlacementMode.Air, _feet.Mode);
        }

        [TestCase(FootPlacementMode.Ground)]
        [TestCase(FootPlacementMode.Air)]
        [TestCase(FootPlacementMode.Landing)]
        [TestCase(FootPlacementMode.StepUp)]
        public void FacadeAndStepper_ExposeTheSameFootTargetsInEveryScenario(FootPlacementMode mode)
        {
            float3 root = StartRoot();
            EnterMode(mode, root);
            CreatureRigView rig = CreateRig(root);
            PoseFrame frame = FrameAt(rig, root);
            IPoseLayer facade = _feet;
            IPoseLayer adapter = new StepperLayer(_feet, _settings);

            Assert.AreEqual(PoseLayerKind.Stepper, facade.Kind);
            Assert.AreEqual(facade.Kind, adapter.Kind);

            foreach (CreatureBone bone in Enum.GetValues(typeof(CreatureBone)))
            {
                bool hasFacadeTarget = facade.TryGetTarget(bone, frame, out BoneTarget facadeTarget);
                bool hasAdapterTarget = adapter.TryGetTarget(bone, frame, out BoneTarget adapterTarget);
                bool isFoot = bone == CreatureBone.LeftFoot || bone == CreatureBone.RightFoot;

                Assert.AreEqual(isFoot, hasFacadeTarget, bone.ToString());
                Assert.AreEqual(hasFacadeTarget, hasAdapterTarget, bone.ToString());

                if (hasFacadeTarget)
                    AssertTarget(facadeTarget, adapterTarget);
            }
        }

        [Test]
        public void RepeatedQueriesOrNoQueries_ProduceTheSamePhasesPosesAndLiftoffs()
        {
            CreatureRigView rig = CreateRig(StartRoot());
            FootPlacement withoutQueries = new FootPlacement(footCadenceDependency: _testComposition.Get<FootCadence>(), footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(), footLegIndicesDependency: _testComposition.Get<FootLegIndices>(), footMotionDependency: _testComposition.Get<FootMotion>(), footMotionMathDependency: _testComposition.Get<FootMotionMath>(), footPairTargetsDependency: _testComposition.Get<FootPairTargets>(), footReachDependency: _testComposition.Get<FootReach>(), footReachLimitDependency: _testComposition.Get<FootReachLimit>(), footStepperDependency: _testComposition.Get<FootStepper>(), footTurnRulesDependency: _testComposition.Get<FootTurnRules>(), movementStepDependency: _testComposition.Get<MovementStep>(), pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(), stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(), bonePlacementDependency: _bonePlacement, dodgePoseDependency: _dodgePose);
            bool[] queriedPlanted = { true, true };
            bool[] unqueriedPlanted = { true, true };
            int queriedLifts = 0;
            int unqueriedLifts = 0;

            for (int frameIndex = 0; frameIndex < COMPARED_FRAMES; frameIndex++)
            {
                float z = START_Z + math.min(frameIndex, STOP_FRAME) * RUN_SPEED * FRAME_SECONDS;
                bool isAirborne = frameIndex >= AIR_START_FRAME && frameIndex < AIR_END_FRAME;
                float y = MovementTestWorld.GROUND_HEIGHT + (isAirborne ? AIR_HEIGHT : 0f);
                float3 root = new float3(START_X, y, z);
                quaternion rotation = frameIndex >= TURN_FRAME ? quaternion.RotateY(math.radians(TURN_DEGREES)) : quaternion.identity;
                _feet.Update(root, rotation, _body, isAirborne == false, FRAME_SECONDS, _world, _settings);
                withoutQueries.Update(root, rotation, _body, isAirborne == false, FRAME_SECONDS, _world, _settings);
                rig.transform.SetPositionAndRotation(root, rotation);
                PoseFrame poseFrame = FrameAt(rig, root);

                foreach (CreatureBone bone in _footBones)
                {
                    Transform foot = rig.BoneOf(bone);
                    Vector3 beforePosition = foot.position;
                    Quaternion beforeRotation = foot.rotation;
                    Assert.IsTrue(_feet.TryGetTarget(bone, poseFrame, out BoneTarget first));

                    for (int query = 0; query < REPEATED_QUERIES; query++)
                    {
                        Assert.IsTrue(_feet.TryGetTarget(bone, poseFrame, out BoneTarget repeated));
                        AssertTarget(first, repeated);
                    }

                    Assert.AreEqual(beforePosition, foot.position);
                    Assert.AreEqual(beforeRotation, foot.rotation);
                }

                AssertSameState(_feet, withoutQueries, frameIndex);
                queriedLifts += RememberLifts(_feet, queriedPlanted);
                unqueriedLifts += RememberLifts(withoutQueries, unqueriedPlanted);
            }

            Assert.Greater(queriedLifts, 0);
            Assert.AreEqual(unqueriedLifts, queriedLifts);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TargetQuery_UsesTheDodgeShareFromEachNewFrame(bool useStepper)
        {
            float3 root = StartRoot();
            Update(_feet, root, true);
            CreatureRigView rig = CreateRig(root);
            IPoseLayer layer = useStepper ? new StepperLayer(_feet, _settings) : _feet;
            PoseFrame ordinary = FrameAt(rig, root);
            PoseFrame dodging = FrameAt(rig, root, BoneTarget.FULL_WEIGHT);
            Assert.IsTrue(layer.TryGetTarget(CreatureBone.LeftFoot, ordinary, out BoneTarget before));
            Assert.IsTrue(layer.TryGetTarget(CreatureBone.LeftFoot, dodging, out BoneTarget during));
            Assert.IsTrue(layer.TryGetTarget(CreatureBone.LeftFoot, ordinary, out BoneTarget after));

            Vector3 expectedTrail = Vector3.back * _settings.Pose.DodgeFootTrail * _body.Scale;
            Assert.Greater(expectedTrail.magnitude, POSITION_TOLERANCE);
            AssertPoint(before.Position + expectedTrail, during.Position);
            AssertTarget(before, after);
            Assert.AreEqual(_feet.LeftFoot, (float3)before.Position);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RotatedRigAndBoneParents_DoNotDragAPlantedFootTarget(bool useStepper)
        {
            float3 root = StartRoot();
            Update(_feet, root, true);
            CreatureRigView rig = CreateRig(root);
            IPoseLayer layer = useStepper ? new StepperLayer(_feet, _settings) : _feet;
            PoseFrame frame = FrameAt(rig, root);
            Assert.IsTrue(layer.TryGetTarget(CreatureBone.LeftFoot, frame, out BoneTarget before));
            rig.transform.rotation = Quaternion.Euler(0f, PARENT_TURN_DEGREES, 0f);
            Transform foot = rig.BoneOf(CreatureBone.LeftFoot);
            foot.parent.localRotation *= Quaternion.Euler(REST_TURN_DEGREES, 0f, 0f);
            Vector3 movedByParent = foot.position;
            PoseFrame rotated = FrameAt(rig, root);

            Assert.IsTrue(layer.TryGetTarget(CreatureBone.LeftFoot, rotated, out BoneTarget after));

            AssertTarget(before, after);
            Assert.AreEqual(movedByParent, foot.position, "a query must not place a bone");
            foot.SetPositionAndRotation(after.Position, after.Rotation);
            AssertPoint((Vector3)_feet.LeftFoot, foot.position);
        }

        [Test]
        public void TargetQuery_ReadsTheRigRestFromTheCurrentFrame()
        {
            float3 root = StartRoot();
            Update(_feet, root, true);
            CreatureRigView firstRig = CreateRig(root);
            CreatureRigView secondRig = CreateRig(root);
            Transform foot = secondRig.BoneOf(CreatureBone.LeftFoot);
            foot.localRotation *= Quaternion.Euler(0f, REST_TURN_DEGREES, 0f);
            secondRig.Bind(secondRig.Definition);
            PoseFrame firstFrame = FrameAt(firstRig, root);
            PoseFrame secondFrame = FrameAt(secondRig, root);

            Assert.IsTrue(_feet.TryGetTarget(CreatureBone.LeftFoot, firstFrame, out BoneTarget first));
            Assert.IsTrue(_feet.TryGetTarget(CreatureBone.LeftFoot, secondFrame, out BoneTarget second));

            AssertPoint(first.Position, second.Position);
            Assert.AreEqual(REST_TURN_DEGREES, Quaternion.Angle(first.Rotation, second.Rotation), ROTATION_TOLERANCE);
        }

        private void EnterMode(FootPlacementMode mode, float3 root)
        {
            if (mode == FootPlacementMode.StepUp)
                PlaceLedge();

            Update(_feet, root, true);

            if (mode == FootPlacementMode.Air || mode == FootPlacementMode.Landing)
                Update(_feet, root + new float3(0f, AIR_HEIGHT, 0f), false);

            if (mode == FootPlacementMode.Landing)
                Update(_feet, root, true);

            if (mode == FootPlacementMode.StepUp)
                UpdateStepUp(root);

            Assert.AreEqual(mode, _feet.Mode);
        }

        private void EnterAir(float3 root)
        {
            Update(_feet, root, true);
            Update(_feet, root + new float3(0f, AIR_HEIGHT, 0f), false);
            Assert.AreEqual(FootPlacementMode.Air, _feet.Mode);
        }

        private void Update(FootPlacement feet, float3 root, bool isGrounded)
        {
            feet.Update(root, quaternion.identity, _body, isGrounded, FRAME_SECONDS, _world, _settings);
        }

        private void UpdateStepUp(float3 root)
        {
            _feet.UpdateSteppingUp(root, quaternion.identity, _body, _forward, FRAME_SECONDS, _world, _settings);
        }

        private void PlaceLedge()
        {
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            _world.PlaceBlocksInBox(
                new int3(-LEDGE_HALF_WIDTH, bottom, LEDGE_Z),
                new int3(LEDGE_HALF_WIDTH, bottom, LEDGE_END_Z),
                BlockType.Stone
            );
        }

        private CreatureRigView CreateRig(float3 root)
        {
            if (_hasScene == false)
            {
                _scene = EditorSceneManager.NewPreviewScene();
                _hasScene = true;
            }

            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(TestAssetPaths.CHARACTER_RIG_MODEL);
            CreatureRigDefinition definition = _contentFinder.LoadGameplayAssets().CharacterRig;
            GameObject instance = Object.Instantiate(asset, new InstantiateParameters { scene = _scene });
            _roots.Add(instance);
            instance.transform.position = root;
            CreatureRigView rig = _testComposition.AddComponent<CreatureRigView>(instance);
            rig.Bind(definition);

            return rig;
        }

        private PoseFrame FrameAt(CreatureRigView rig, float3 root, float dodgeShare = 0f)
        {
            HumanoidPoseInput input = InputAt(root, true);

            return new PoseFrame(input, rig, _body, 0f, 0f, 0f, _world, _settings, dodgePoseShare: dodgeShare, movementStepDependency: _testComposition.Get<MovementStep>());
        }

        private HumanoidPoseInput InputAt(float3 root, bool isGrounded)
        {
            return new HumanoidPoseInput
            {
                Clock = new PoseClock(0, 0f, FRAME_SECONDS, 0f),
                RootPosition = root,
                RootRotation = Quaternion.identity,
                IsGrounded = isGrounded
            };
        }

        private float3 StartRoot()
        {
            return new GroundPositionFinder().At(START_X, START_Z);
        }

        private void AssertSameState(FootPlacement queried, FootPlacement unqueried, int frame)
        {
            string message = "frame " + frame;
            Assert.AreEqual(unqueried.Mode, queried.Mode, message);
            Assert.AreEqual(unqueried.GaitIndex, queried.GaitIndex, message);
            Assert.AreEqual(unqueried.GaitPhase, queried.GaitPhase, message);
            Assert.AreEqual(unqueried.BodyVelocity, queried.BodyVelocity, message);
            Assert.AreEqual(unqueried.IsAirborne, queried.IsAirborne, message);
            Assert.AreEqual(unqueried.HipOf(FIRST_PAIR), queried.HipOf(FIRST_PAIR), message);
            Assert.AreEqual(unqueried.IsPairHopping(FIRST_PAIR), queried.IsPairHopping(FIRST_PAIR), message);

            for (int leg = LEFT; leg <= RIGHT; leg++)
            {
                Assert.AreEqual(unqueried.FootOf(leg), queried.FootOf(leg), message);
                Assert.AreEqual(unqueried.FootHomeOf(leg), queried.FootHomeOf(leg), message);
                Assert.AreEqual(unqueried.FootYawOf(leg), queried.FootYawOf(leg), message);
                Assert.AreEqual(unqueried.FootPitchOf(leg), queried.FootPitchOf(leg), message);
                Assert.AreEqual(unqueried.IsPlanted(leg), queried.IsPlanted(leg), message);
            }
        }

        private int RememberLifts(FootPlacement feet, bool[] planted)
        {
            int lifts = 0;

            for (int leg = LEFT; leg <= RIGHT; leg++)
            {
                if (planted[leg] && feet.IsPlanted(leg) == false)
                    lifts++;

                planted[leg] = feet.IsPlanted(leg);
            }

            return lifts;
        }

        private void AssertTarget(BoneTarget expected, BoneTarget actual)
        {
            AssertPoint(expected.Position, actual.Position);
            Assert.LessOrEqual(Quaternion.Angle(expected.Rotation, actual.Rotation), ROTATION_TOLERANCE);
            Assert.AreEqual(expected.HasPosition, actual.HasPosition);
            Assert.AreEqual(expected.HasRotation, actual.HasRotation);
            Assert.AreEqual(expected.Weight, actual.Weight);
            Assert.AreEqual(expected.IsAddition, actual.IsAddition);
            Assert.AreEqual(expected.IsInBoneAxes, actual.IsInBoneAxes);
        }

        private void AssertPoint(Vector3 expected, Vector3 actual)
        {
            Assert.LessOrEqual(Vector3.Distance(expected, actual), POSITION_TOLERANCE);
        }
    }
}