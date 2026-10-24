using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class PoseTrackDraftTests
    {
        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const float FULL_WEIGHT = 1f;
        private const float HALF_WEIGHT = 0.5f;
        private const float BODY_LEAN = 90f;
        private const float TORSO_LEAN = 60f;
        private const float PIVOT_HEIGHT = 1.1f;
        private const float BOB_HEIGHT = 0.04f;
        private const float BOB_TOP = 0.25f;
        private const float LEG_LENGTH_SHARE = 0.5f;
        private const float FOOT_TRAVEL = 0.2f;
        private const float TOE_LEAN = 45f;
        private const float ANKLE_BACK = 0.08f;
        private const float POSITION_TOLERANCE = 0.0001f;
        private const float ROTATION_TOLERANCE = 0.01f;

        private readonly Vector3 _rootPosition = new Vector3(2f, 3f, 4f);
        private readonly Quaternion _heading = Quaternion.Euler(0f, 35f, 0f);
        private readonly Vector3 _handPoint = new Vector3(0.4f, 0.2f, 0.3f);
        private readonly Vector3 _handOffset = new Vector3(0.2f, -0.1f, 0.3f);

        private readonly List<Object> _created = new List<Object>();

        private CreatureRigView _rig;
        private CharacterProportions _body;
        private CharacterAnimationSettings _animation;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly PoseTrackFactory _poseTrackFactory;
        private readonly PoseTrackValidator _poseTrackValidator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PoseTrackDraftTests()
        {
            _characterProportionCalculator = _testComposition.Get<CharacterProportionCalculator>();
            _poseTrackFactory = _testComposition.Get<PoseTrackFactory>();
            _poseTrackValidator = _testComposition.Get<PoseTrackValidator>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        [TestCase(1f, 0f)]
        [TestCase(1f, HALF_WEIGHT)]
        [TestCase(1f, FULL_WEIGHT)]
        [TestCase(0.72f, HALF_WEIGHT)]
        public void MissingHips_FadesThePivotOnceAndGivesItsWeightToTheBodyFrame(float scale, float blend)
        {
            CreateRig(scale);
            Vector3 sourceHips = Bone(CreatureBone.Hips).position;
            PosePartMotion hand = new PosePartMotion(PosePart.RightHand, new PosePartKey(_handPoint))
                .FromAnchor(PoseAnchor.Root, PosePointFrame.Body);
            PoseTrack track = CreateTrack(Cycle("Leaning", Hips(BODY_LEAN), hand), Cycle("Hand only", hand));
            PoseTrackDraftContext context = ContextOf(track, blend);
            float weight = FULL_WEIGHT - blend;
            Quaternion targetTurn = Quaternion.AngleAxis(BODY_LEAN, Vector3.right);
            Vector3 pivot = _rig.transform.TransformPoint(context.BodyPivot);
            Vector3 targetHips = pivot + _heading * targetTurn * (_rig.RestPositionOf(CreatureBone.Hips) - context.BodyPivot);
            Vector3 expectedHips = Vector3.Lerp(sourceHips, targetHips, weight);
            Quaternion bodyTurn = Quaternion.AngleAxis(BODY_LEAN * weight, Vector3.right);
            Vector3 expectedHand = _rootPosition + _heading * bodyTurn * (_handPoint * scale);

            new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            ).PlaceOver(context);

            AssertPoint(Bone(CreatureBone.Hips).position, expectedHips);
            AssertRotation(Bone(CreatureBone.Hips).rotation, _heading * bodyTurn * _rig.RestRotationOf(CreatureBone.Hips));
            AssertPoint(Bone(CreatureBone.RightHand).position, expectedHand);
            AssertRoot();
        }

        [TestCase(0f)]
        [TestCase(HALF_WEIGHT)]
        [TestCase(FULL_WEIGHT)]
        public void MissingTorsoAndAppearingHead_FadeFromThePlacedParentsWithoutAJump(float blend)
        {
            CreateRig(FULL_WEIGHT);
            PosePartMotion torso = new PosePartMotion(PosePart.Torso, new PosePartKey(Vector3.zero).WithLean(TORSO_LEAN));
            PosePartMotion head = new PosePartMotion(PosePart.Head, new PosePartKey(Vector3.zero));
            PoseTrack track = CreateTrack(Cycle("Torso only", torso), Cycle("Head only", head));
            float torsoLean = TORSO_LEAN * (FULL_WEIGHT - blend);
            float neckLean = torsoLean * (FULL_WEIGHT - blend * HALF_WEIGHT);
            float headLean = torsoLean * (FULL_WEIGHT - blend);

            new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            ).PlaceOver(ContextOf(track, blend));

            AssertBoneLean(CreatureBone.Spine, torsoLean);
            AssertBoneLean(CreatureBone.Chest, torsoLean);
            AssertBoneLean(CreatureBone.Neck, neckLean);
            AssertBoneLean(CreatureBone.Head, headLean);
        }

        [TestCase(0.001f)]
        [TestCase(HALF_WEIGHT)]
        public void AppearingHand_FadesFromItsParentAfterTheBodyHasTurned(float blend)
        {
            CreateRig(FULL_WEIGHT);
            Vector3 sourceHips = Bone(CreatureBone.Hips).position;
            Vector3 sourceHand = Bone(CreatureBone.RightHand).position;
            PosePartMotion hand = new PosePartMotion(PosePart.RightHand, new PosePartKey(_handPoint)).FromAnchor(PoseAnchor.Root);
            PoseTrack track = CreateTrack(Cycle("Body only", Hips(BODY_LEAN)), Cycle("Body and hand", Hips(BODY_LEAN), hand));
            Quaternion bodyTurn = Quaternion.AngleAxis(BODY_LEAN, Vector3.right);
            Vector3 pivot = _rig.transform.TransformPoint(Vector3.up * PIVOT_HEIGHT);
            Vector3 hips = pivot + _heading * bodyTurn * (_rig.RestPositionOf(CreatureBone.Hips) - Vector3.up * PIVOT_HEIGHT);
            Vector3 placedHand = hips + _heading * bodyTurn * Quaternion.Inverse(_heading) * (sourceHand - sourceHips);
            Vector3 targetHand = _rig.transform.TransformPoint(_handPoint);
            Quaternion placedRotation = _heading * bodyTurn * _rig.RestRotationOf(CreatureBone.RightHand);
            Quaternion targetRotation = _heading * _rig.RestRotationOf(CreatureBone.RightHand);

            new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            ).PlaceOver(ContextOf(track, blend));

            AssertPoint(Bone(CreatureBone.RightHand).position, Vector3.Lerp(placedHand, targetHand, blend));
            AssertRotation(Bone(CreatureBone.RightHand).rotation, Quaternion.Slerp(placedRotation, targetRotation, blend));
        }

        [TestCase(1f)]
        [TestCase(0.72f)]
        public void Composer_LeavesMissingHandsToTheLowerLayerAtTheirNewShoulders(float scale)
        {
            CreateRig(scale);
            PoseTrack track = CreateTrack(Cycle("Body only", Hips(BODY_LEAN)));
            DraftPose pose = new DraftPose(ContextOf(track, 0f));
            OverlayPoseLayer overlay = new OverlayPoseLayer(PoseLayerKind.Swim, pose);
            IPoseLayer[] layers = { new ShoulderHands(this), overlay };
            PoseFrame frame = FrameOf();

            new PoseComposer(boneBlenderDependency: _testComposition.Get<BoneBlender>()).Compose(layers, frame, CreatureBone.RightHand);

            Assert.That(overlay.TryGetTarget(CreatureBone.LeftHand, frame, out BoneTarget _), Is.False);
            Assert.That(overlay.TryGetTarget(CreatureBone.RightHand, frame, out BoneTarget _), Is.False);
            AssertPoint(Bone(CreatureBone.LeftHand).position, HandAtShoulder(CreatureBone.LeftHand, frame));
            AssertPoint(Bone(CreatureBone.RightHand).position, HandAtShoulder(CreatureBone.RightHand, frame));
            AssertBoneLean(CreatureBone.LeftHand, 0f);
            AssertBoneLean(CreatureBone.RightHand, 0f);
            AssertRoot();
        }

        [Test]
        public void IncompatibleAnchors_ReportAnErrorAndLeaveThePartBeneath()
        {
            CreateRig(FULL_WEIGHT);
            Transform hand = Bone(CreatureBone.RightHand);
            Vector3 sourcePoint = hand.position;
            Quaternion sourceRotation = hand.rotation;
            PosePartMotion first = new PosePartMotion(PosePart.RightHand, new PosePartKey(_handPoint)).FromAnchor(PoseAnchor.Root);
            PosePartMotion second = new PosePartMotion(PosePart.RightHand, new PosePartKey(_handPoint)).FromAnchor(PoseAnchor.Shoulder);
            PoseTrack track = CreateTrack(Cycle("Root", first), Cycle("Shoulder", second));
            PoseTrackDraft draft = new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            );
            LogAssert.Expect(LogType.Error, "The cyclic pose blends parts with incompatible anchor, frame, units or reach rules.");

            draft.PlaceOver(ContextOf(track, HALF_WEIGHT));

            Assert.That(draft.IsPosed(CreatureBone.RightHand), Is.False);
            AssertPoint(hand.position, sourcePoint);
            AssertRotation(hand.rotation, sourceRotation);
        }

        [Test]
        public void MissingGliderBar_ReportsAnErrorInsteadOfUsingTheWorldOrigin()
        {
            CreateRig(FULL_WEIGHT);
            Transform hand = Bone(CreatureBone.LeftHand);
            Vector3 sourcePoint = hand.position;
            Quaternion sourceRotation = hand.rotation;
            PosePartMotion motion = new PosePartMotion(PosePart.LeftHand, new PosePartKey(_handPoint)).FromAnchor(PoseAnchor.GliderBar);
            PoseTrack track = CreateTrack(Cycle("Bar grip", motion));
            PoseTrackDraft draft = new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            );
            LogAssert.Expect(LogType.Error, "The pose asks for a glider bar, but its owner provides no grip anchors.");

            draft.PlaceOver(ContextOf(track, 0f));

            Assert.That(draft.IsPosed(CreatureBone.LeftHand), Is.False);
            Assert.That(draft.TryGetPointSpace(motion, out PoseAnchorSpace _), Is.False);
            AssertPoint(hand.position, sourcePoint);
            AssertRotation(hand.rotation, sourceRotation);
        }

        [TestCase(0f)]
        [TestCase(1f)]
        public void CollapsedLegPointFrame_LeavesTheFootToItsParentAndDisablesEditing(float gravity)
        {
            CreateRig(FULL_WEIGHT);
            Vector3 sourceHips = Bone(CreatureBone.Hips).position;
            Vector3 sourceFoot = Bone(CreatureBone.LeftFoot).position;
            Vector3 axis = gravity == 0f ? Vector3.zero : Vector3.up;
            PosePartMotion foot = new PosePartMotion(PosePart.LeftFoot, new PosePartKey(new Vector3(-FULL_WEIGHT, LEG_LENGTH_SHARE, FOOT_TRAVEL)))
                .FromAnchor(PoseAnchor.Hips).WithLegScale(axis, gravity);
            PoseTrack track = CreateTrack(Cycle("Collapsed leg", Hips(BODY_LEAN), foot));
            List<string> problems = new List<string>();
            _poseTrackValidator.AddProblemsOf(track, problems);
            Assert.That(problems.Count, Is.EqualTo(gravity == 0f ? 1 : 0), "the obvious zero pair is invalid; cancellation depends on the current frame");
            PoseTrackDraftContext context = ContextOf(track, 0f);
            DraftPose pose = new DraftPose(context);
            OverlayPoseLayer overlay = new OverlayPoseLayer(PoseLayerKind.Swim, pose);
            IPoseLayer[] layers = { overlay };
            PoseFrame frame = FrameOf();
            Quaternion bodyTurn = Quaternion.AngleAxis(BODY_LEAN, Vector3.right);
            Vector3 pivot = _rig.transform.TransformPoint(context.BodyPivot);
            Vector3 targetHips = pivot + _heading * bodyTurn * (_rig.RestPositionOf(CreatureBone.Hips) - context.BodyPivot);
            Vector3 inheritedFoot = targetHips + _heading * bodyTurn * Quaternion.Inverse(_heading) * (sourceFoot - sourceHips);
            LogAssert.Expect(LogType.Error, "The pose has a leg point frame with no vertical axis.");

            new PoseComposer(boneBlenderDependency: _testComposition.Get<BoneBlender>()).Compose(layers, frame, CreatureBone.RightHand);

            Assert.That(overlay.TryGetTarget(CreatureBone.LeftFoot, frame, out BoneTarget _), Is.False);
            Assert.That(pose.TryGetPointSpace(foot, out PoseAnchorSpace _), Is.False);
            AssertPoint(Bone(CreatureBone.LeftFoot).position, inheritedFoot);
            AssertRoot();
        }

        [TestCase(1f)]
        [TestCase(0.72f)]
        public void BusyBody_KeepsTheBobAndAnkleKickAtTheLegsWeight(float scale)
        {
            CreateRig(scale);
            Vector3 sourceHips = Bone(CreatureBone.Hips).position;
            Quaternion sourceRotation = Bone(CreatureBone.Hips).rotation;
            PosePartMotion hips = Hips(BODY_LEAN).WithPointCycles(new PosePointCycle(Vector3.up * BOB_HEIGHT).WithClock(PoseCycleClock.Secondary).InWorld(PoseCycleWeight.Legs)
            );
            PosePartMotion foot = new PosePartMotion(PosePart.LeftFoot, new PosePartKey(new Vector3(-FULL_WEIGHT, LEG_LENGTH_SHARE, FOOT_TRAVEL)).WithLean(TOE_LEAN))
                .FromAnchor(PoseAnchor.Hips, PosePointFrame.PlacedHips).WithLegScale(Vector3.down)
                .WithAnklePivot(ANKLE_BACK).WithReach(PoseReachMode.Target);
            PoseTrack track = CreateTrack(Cycle("Legs only during action", hips, foot));
            PoseTrackDraftContext context = ContextOf(track, 0f);
            context.BodyWeight = 0f;
            context.Clocks = new PoseCycleTime(0f, BOB_TOP);
            Vector3 expectedHips = sourceHips + Vector3.up * (BOB_HEIGHT * scale);
            Vector3 ankle = expectedHips + _heading * new Vector3(-_body.StanceHalfWidth, -_body.LegReach * LEG_LENGTH_SHARE, FOOT_TRAVEL * scale);
            Quaternion pitch = Quaternion.AngleAxis(TOE_LEAN, Vector3.right);
            Vector3 ankleFromFoot = new Vector3(0f, _body.AnkleHeight, -ANKLE_BACK * scale);
            Vector3 expectedFoot = ankle - _heading * pitch * ankleFromFoot;

            new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            ).PlaceOver(context);

            AssertPoint(Bone(CreatureBone.Hips).position, expectedHips);
            AssertRotation(Bone(CreatureBone.Hips).rotation, sourceRotation);
            AssertPoint(Bone(CreatureBone.LeftFoot).position, expectedFoot);
            AssertRotation(Bone(CreatureBone.LeftFoot).rotation, _heading * pitch * _rig.RestRotationOf(CreatureBone.LeftFoot));
            Assert.That(Vector3.Distance(ankle, expectedHips), Is.LessThan(_body.LegReach));
            AssertRoot();
        }

        private void CreateRig(float scale)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            _animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);
            Assert.IsNotNull(model, MODEL_PATH);
            Assert.IsNotNull(definition, RIG_PATH);
            Assert.IsNotNull(_animation, ANIMATION_PATH);
            GameObject root = new GameObject("Pose track draft test");
            _created.Add(root);
            root.transform.SetPositionAndRotation(_rootPosition, _heading);
            GameObject armature = Object.Instantiate(model, root.transform, false);
            armature.transform.localScale *= scale;
            _rig = _testComposition.AddComponent<CreatureRigView>(root);
            _rig.Bind(definition);
            _body = _characterProportionCalculator.Of(_rig, FULL_WEIGHT, _animation);
            Assert.That(_body.Scale, Is.EqualTo(scale).Within(POSITION_TOLERANCE));
        }

        private PoseTrack CreateTrack(params PoseTrackPhase[] phases)
        {
            PoseTrack track = _poseTrackFactory.Create(phases);
            _created.Add(track);

            return track;
        }

        private PoseTrackDraftContext ContextOf(PoseTrack track, float blend)
        {
            return new PoseTrackDraftContext
            {
                Track = track,
                FirstPhase = 0,
                SecondPhase = track.PhaseCount - 1,
                Blend = blend,
                Frame = FrameOf(),
                PoseRotation = _heading,
                BodyPivot = Vector3.up * PIVOT_HEIGHT,
                BodyWeight = FULL_WEIGHT,
                LegsWeight = FULL_WEIGHT
            };
        }

        private PoseFrame FrameOf()
        {
            return new PoseFrame(default, _rig, _body, 0f, 0f, 0f, null, _animation, movementStepDependency: _testComposition.Get<MovementStep>());
        }

        private Transform Bone(CreatureBone bone)
        {
            return _rig.BoneOf(bone);
        }

        private void AssertBoneLean(CreatureBone bone, float degrees)
        {
            Quaternion rotation = _heading * Quaternion.AngleAxis(degrees, Vector3.right) * _rig.RestRotationOf(bone);
            AssertRotation(Bone(bone).rotation, rotation);
        }

        private void AssertRoot()
        {
            AssertPoint(_rig.transform.position, _rootPosition);
            AssertRotation(_rig.transform.rotation, _heading);
        }

        private PoseTrackPhase Cycle(string name, params PosePartMotion[] parts)
        {
            return new PoseTrackPhase(name, parts).WithCycle();
        }

        private PosePartMotion Hips(float lean)
        {
            return new PosePartMotion(PosePart.Hips, new PosePartKey(Vector3.zero).WithLean(lean))
                .FromAnchor(PoseAnchor.BodyPivot, PosePointFrame.Body).WithRotationFrame(PosePointFrame.Root);
        }

        private Vector3 HandAtShoulder(CreatureBone hand, in PoseFrame frame)
        {
            CreatureBone shoulder = hand == CreatureBone.LeftHand ? CreatureBone.LeftUpperArm : CreatureBone.RightUpperArm;
            Vector3 offset = _handOffset;
            offset.x *= hand == CreatureBone.LeftHand ? -FULL_WEIGHT : FULL_WEIGHT;

            return frame.Rig.BoneOf(shoulder).position + frame.RigTransform.rotation * (offset * frame.Body.Scale);
        }

        private void AssertPoint(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(POSITION_TOLERANCE), "world point");
        }

        private void AssertRotation(Quaternion actual, Quaternion expected)
        {
            Assert.That(Quaternion.Angle(actual, expected), Is.LessThan(ROTATION_TOLERANCE), "world rotation");
        }

        private sealed class DraftPose : IPartialOverlayPose
        {
            private readonly PoseTrackDraft _draft;
            private PoseTrackDraftContext _context;
            private readonly AuthoringComposition _testComposition = new AuthoringComposition();

            public DraftPose(PoseTrackDraftContext context)
            {
                _draft = new PoseTrackDraft(
                    footReachDependency: _testComposition.Get<FootReach>(),
                    posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                    poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                    wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
                );
                _context = context;
            }

            public bool IsShown => true;

            public IReadOnlyList<CreatureBone> PlacedBones => _draft.PlacedBones;

            public void PlaceOver(in PoseFrame frame)
            {
                _context.Frame = frame;
                _draft.PlaceOver(_context);
            }

            public bool IsPosed(CreatureBone bone)
            {
                return _draft.IsPosed(bone);
            }

            public bool TryGetPointSpace(PosePartMotion motion, out PoseAnchorSpace space)
            {
                return _draft.TryGetPointSpace(motion, out space);
            }
        }

        private sealed class ShoulderHands : IPoseLayer
        {
            private readonly PoseTrackDraftTests _owner;

            public ShoulderHands(PoseTrackDraftTests owner)
            {
                _owner = owner;
            }

            public PoseLayerKind Kind => PoseLayerKind.BodyMotion;

            public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
            {
                target = default;
                bool isHand = bone == CreatureBone.LeftHand || bone == CreatureBone.RightHand;

                if (isHand == false)
                    return false;

                Quaternion rotation = frame.RigTransform.rotation * frame.Rig.RestRotationOf(bone);
                target = new BoneTarget(_owner.HandAtShoulder(bone, frame), true, rotation, true, FULL_WEIGHT, false);

                return true;
            }
        }
    }
}
