using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class PoseClimbTrackTests
    {
        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const float FULL_WEIGHT = 1f;
        private const float HALF_WEIGHT = 0.5f;
        private const float TURN_DEGREES = 60f;
        private const float CORRECTION_DEGREES = 30f;
        private const float HEAD_UP_DEGREES = -35f;
        private const float POSITION_TOLERANCE = 0.0001f;
        private const double ROTATION_COMPONENT_TOLERANCE = 1e-6;
        private const string MISSING_ENDPOINT_ERROR = "The pose has an undefined endpoint anchor, contact or surface normal.";

        private readonly List<Object> _created = new List<Object>();

        private CreatureRigView _rig;
        private CharacterProportions _body;
        private CharacterAnimationSettings _animation;
        private Scene _scene;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly PoseTrackFactory _poseTrackFactory;
        private readonly PoseTrackSampler _poseTrackSampler;
        private readonly PoseTrackValidator _poseTrackValidator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PoseClimbTrackTests()
        {
            _characterProportionCalculator = _testComposition.Get<CharacterProportionCalculator>();
            _poseTrackFactory = _testComposition.Get<PoseTrackFactory>();
            _poseTrackSampler = _testComposition.Get<PoseTrackSampler>();
            _poseTrackValidator = _testComposition.Get<PoseTrackValidator>();
        }

        [SetUp]
        public void SetUp()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            _animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);
            Assert.IsNotNull(model, MODEL_PATH);
            Assert.IsNotNull(definition, RIG_PATH);
            Assert.IsNotNull(_animation, ANIMATION_PATH);
            _scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            GameObject root = new GameObject("Climb track test") { hideFlags = HideFlags.HideAndDontSave };
            _created.Add(root);
            SceneManager.MoveGameObjectToScene(root, _scene);
            root.transform.position = new Vector3(2f, 3f, 4f);
            Object.Instantiate(model, root.transform, false);
            _rig = _testComposition.AddComponent<CreatureRigView>(root);
            _rig.Bind(definition);
            _body = _characterProportionCalculator.Of(_rig, FULL_WEIGHT, _animation);
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = _created.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(_created[index]);

            _created.Clear();

            if (_scene.IsValid())
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(_scene);
        }

        [Test]
        public void PointAndAngleClocks_UseIndependentWindowsAndClampAtTheirEndpoints()
        {
            PosePartMotion motion = new PosePartMotion(
                PosePart.RightHand, new PosePartKey(Vector3.zero), new PosePartKey(Vector3.right).WithLean(TURN_DEGREES)
            ).WithPointProgress(new PoseProgress(PoseProgressSource.Main).WithRange(0.25f, 0.75f).WithCurve(PoseProgressCurve.SmoothStep))
                .WithAngleProgress(new PoseProgress(PoseProgressSource.Secondary).WithCurve(PoseProgressCurve.Linear));
            PoseTrackPhase phase = new PoseTrackPhase("Separate clocks", motion).WithHoldShare(HALF_WEIGHT).WithEase(2f);
            PosePartSample[] samples = new PosePartSample[_poseTrackSampler.PartCount];
            _poseTrackSampler.Sample(phase, 0.9f, new PoseCycleTime(0.375f, 0.25f), samples);

            AssertPoint(samples[(int)PosePart.RightHand].Point, Vector3.right * 0.15625f);
            Assert.That(samples[(int)PosePart.RightHand].LeanDegrees, Is.EqualTo(15f));
            _poseTrackSampler.Sample(phase, 0.9f, new PoseCycleTime(0.1f, 0.25f), samples);
            AssertPoint(samples[(int)PosePart.RightHand].Point, Vector3.zero);
            _poseTrackSampler.Sample(phase, 0.9f, new PoseCycleTime(0.9f, 0.25f), samples);
            AssertPoint(samples[(int)PosePart.RightHand].Point, Vector3.right);
            Assert.That(samples[(int)PosePart.RightHand].LeanDegrees, Is.EqualTo(15f));
        }

        [Test]
        public void ReversedClockWindow_IsRejectedInsteadOfPlayingAnAmbiguousTransition()
        {
            PosePartMotion motion = new PosePartMotion(PosePart.LeftFoot, new PosePartKey(Vector3.zero))
                .WithPointProgress(new PoseProgress(PoseProgressSource.Main).WithRange(0.75f, 0.25f));
            PoseTrack track = CreateTrack(motion);
            List<string> problems = new List<string>();
            _poseTrackValidator.AddProblemsOf(track, problems);

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("invalid progress source or range"));
        }

        [Test]
        public void LostFromContact_WithExplicitFallbackStartsAtTheCapturedFoot()
        {
            Transform foot = Bone(CreatureBone.LeftFoot);
            Vector3 beneath = foot.position;
            Vector3 ledge = beneath + new Vector3(0.2f, 0.4f, 0.3f);
            PosePartMotion motion = ExternalMotion(PosePart.LeftFoot).WithFromFallback(PosePointFallback.PoseBeneath);
            PoseTrackDraftContext context = ContextOf(CreateTrack(motion), HALF_WEIGHT);
            context.AnchorPoints.Set(PosePart.LeftFoot, PoseTrackKey.From, new PoseAnchorPoint(beneath + Vector3.down * 10f, Vector3.forward, false));
            context.AnchorPoints.Set(PosePart.LeftFoot, PoseTrackKey.To, new PoseAnchorPoint(ledge, Vector3.forward));
            PoseTrackDraft draft = new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            );

            draft.PlaceOver(context);

            Assert.That(draft.TryGetPointTarget(PosePart.LeftFoot, out PosePointTarget target), Is.True);
            AssertPoint(target.RequestedPoint, Vector3.Lerp(beneath, ledge, HALF_WEIGHT));
            AssertPoint(foot.position, target.RequestedPoint);
            AssertPoint(draft.BeneathPointOf(CreatureBone.LeftFoot), beneath);
        }

        [Test]
        public void MissingFromContact_BlendsEachPhasesFallbackContributionBeforePlacement()
        {
            Vector3 beneath = Bone(CreatureBone.LeftFoot).position;
            PosePartMotion first = ExternalMotion(PosePart.LeftFoot)
                .WithFromFallback(PosePointFallback.PoseBeneath)
                .WithPointProgress(new PoseProgress(PoseProgressSource.Main).WithCurve(PoseProgressCurve.Linear));
            PosePartMotion second = new PosePartMotion(PosePart.LeftFoot, new PosePartKey(Vector3.right), new PosePartKey(Vector3.right))
                .FromAnchor(PoseAnchor.ExternalFrom).WithToAnchor(PoseAnchor.ExternalTo)
                .WithFromFallback(PosePointFallback.PoseBeneath)
                .WithPointProgress(new PoseProgress(PoseProgressSource.Secondary).WithCurve(PoseProgressCurve.Linear));
            PoseTrack track = _poseTrackFactory.Create(new PoseTrackPhase("First", first), new PoseTrackPhase("Second", second));
            _created.Add(track);
            PoseTrackDraftContext context = ContextOf(track, 0f);
            context.SecondPhase = 1;
            context.Blend = HALF_WEIGHT;
            context.Clocks = new PoseCycleTime(0f, FULL_WEIGHT);
            context.AnchorPoints.Set(PosePart.LeftFoot, PoseTrackKey.From, new PoseAnchorPoint(beneath + Vector3.right * 10f, Vector3.forward, false));
            context.AnchorPoints.Set(PosePart.LeftFoot, PoseTrackKey.To, new PoseAnchorPoint(beneath + Vector3.right * 20f, Vector3.forward));
            PoseTrackDraft draft = new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            );

            draft.PlaceOver(context);

            Assert.That(draft.TryGetPointTarget(PosePart.LeftFoot, out PosePointTarget target), Is.True);
            AssertPoint(target.RequestedPoint, beneath + Vector3.right * 10.5f);
        }

        [Test]
        public void LostFromContact_WithoutFallbackLeavesThePartToTheLowerPose()
        {
            Transform foot = Bone(CreatureBone.LeftFoot);
            Vector3 beneath = foot.position;
            PosePartMotion motion = ExternalMotion(PosePart.LeftFoot);
            PoseTrackDraftContext context = ContextOf(CreateTrack(motion), HALF_WEIGHT);
            context.AnchorPoints.Set(PosePart.LeftFoot, PoseTrackKey.From, new PoseAnchorPoint(beneath, Vector3.forward, false));
            context.AnchorPoints.Set(PosePart.LeftFoot, PoseTrackKey.To, new PoseAnchorPoint(beneath + Vector3.up, Vector3.forward));
            PoseTrackDraft draft = new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            );
            LogAssert.Expect(LogType.Error, MISSING_ENDPOINT_ERROR);

            draft.PlaceOver(context);

            Assert.That(draft.IsPosed(CreatureBone.LeftFoot), Is.False);
            Assert.That(draft.TryGetPointTarget(PosePart.LeftFoot, out PosePointTarget _), Is.False);
            AssertPoint(foot.position, beneath);
        }

        [Test]
        public void LostFromContact_ArcEditingUsesTheRealStartWhileTheFromKeyEditsTheProbe()
        {
            Vector3 beneath = Bone(CreatureBone.LeftFoot).position;
            Vector3 probe = beneath + Vector3.down * 10f;
            Vector3 ledge = beneath + new Vector3(0.2f, 0.4f, 0.3f);
            PosePartMotion motion = ExternalMotion(PosePart.LeftFoot).WithFromFallback(PosePointFallback.PoseBeneath);
            PoseTrackDraftContext context = ContextOf(CreateTrack(motion), HALF_WEIGHT);
            context.AnchorPoints.Set(PosePart.LeftFoot, PoseTrackKey.From, new PoseAnchorPoint(probe, Vector3.forward, false));
            context.AnchorPoints.Set(PosePart.LeftFoot, PoseTrackKey.To, new PoseAnchorPoint(ledge, Vector3.forward));
            PoseTrackDraft draft = new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            );
            draft.Prepare(context);

            Assert.That(draft.TryGetPointSpace(motion, PoseTrackKey.From, out PoseAnchorSpace fromSpace), Is.True);
            Assert.That(draft.TryGetPointSpace(motion, PoseTrackKey.Arc, out PoseAnchorSpace arcSpace), Is.True);
            AssertPoint(fromSpace.PointOf(Vector3.zero), probe);
            AssertPoint(arcSpace.PointOf(Vector3.zero), Vector3.Lerp(beneath, ledge, HALF_WEIGHT));
        }

        [TestCase(1f)]
        [TestCase(2f)]
        public void SurfaceReach_KeepsTheContactPlaneWhileShorteningTheMotionAlongIt(float normalLength)
        {
            Vector3 shoulder = Bone(CreatureBone.RightUpperArm).position;
            Vector3 requested = shoulder + new Vector3(2f, 0f, 0.6f);
            Vector3 expected = shoulder + new Vector3(0.8f, 0f, 0.6f);
            PosePartMotion motion = ExternalMotion(PosePart.RightHand).WithReach(PoseReachMode.SurfaceTarget);
            PoseTrackDraftContext context = ContextOf(CreateTrack(motion), HALF_WEIGHT);
            context.HandReach = FULL_WEIGHT;
            PoseAnchorPoint anchor = new PoseAnchorPoint(requested, Vector3.forward * normalLength);
            context.AnchorPoints.Set(PosePart.RightHand, PoseTrackKey.From, anchor);
            context.AnchorPoints.Set(PosePart.RightHand, PoseTrackKey.To, anchor);
            PoseTrackDraft draft = new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            );

            draft.PlaceOver(context);

            Assert.That(draft.TryGetPointTarget(PosePart.RightHand, out PosePointTarget target), Is.True);
            AssertPoint(target.RequestedPoint, requested);
            AssertPoint(target.LimitedPoint, expected);
            AssertPoint(target.ToSurface, Vector3.forward);
            AssertPoint(Bone(CreatureBone.RightHand).position, expected);
            Assert.That(Vector3.Dot(target.LimitedPoint - shoulder, target.ToSurface), Is.EqualTo(0.6f).Within(POSITION_TOLERANCE));
            Assert.That(Vector3.Distance(target.LimitedPoint, shoulder), Is.EqualTo(FULL_WEIGHT).Within(POSITION_TOLERANCE));
        }

        [Test]
        public void HeadOnly_LeavesTheNeckUnwrittenAndTurnsOnlyTheHead()
        {
            Transform neck = Bone(CreatureBone.Neck);
            neck.rotation = Quaternion.Euler(0f, 22f, 0f) * _rig.RestRotationOf(CreatureBone.Neck);
            Vector3 neckPoint = neck.position;
            Quaternion neckRotation = neck.rotation;
            PosePartMotion motion = new PosePartMotion(PosePart.Head, new PosePartKey(Vector3.zero).WithLean(HEAD_UP_DEGREES)).WithHeadOnly();
            PoseTrackDraft draft = new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            );

            draft.PlaceOver(ContextOf(CreateTrack(motion), 0f));

            Assert.That(draft.IsPosed(CreatureBone.Neck), Is.False);
            Assert.That(draft.IsPosed(CreatureBone.Head), Is.True);
            AssertPoint(neck.position, neckPoint);
            AssertRotation(neck.rotation, neckRotation);
            AssertRotation(Bone(CreatureBone.Head).rotation, Quaternion.AngleAxis(HEAD_UP_DEGREES, Vector3.right) * _rig.RestRotationOf(CreatureBone.Head));
        }

        [Test]
        public void BodyConstraintRetries_AlwaysBlendWithTheSingleOriginalCapture()
        {
            Transform hips = Bone(CreatureBone.Hips);
            Vector3 beneath = hips.position;
            Quaternion beneathRotation = hips.rotation;
            Vector3 requested = beneath + new Vector3(0.2f, 0.3f, 0.4f);
            PosePartMotion motion = new PosePartMotion(PosePart.Hips, new PosePartKey(Vector3.zero).WithLean(TURN_DEGREES))
                .FromAnchor(PoseAnchor.ExternalFrom).WithToAnchor(PoseAnchor.ExternalTo);
            PoseTrackDraftContext context = ContextOf(CreateTrack(motion), 0f);
            context.BodyWeight = HALF_WEIGHT;
            SetEndpoints(context.AnchorPoints, PosePart.Hips, requested, requested);
            PoseTrackDraft draft = new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            );
            PoseBodyCorrection correction = new PoseBodyCorrection { LeanDeltaDegrees = CORRECTION_DEGREES, WorldOffset = Vector3.up * 0.4f };
            draft.Prepare(context);

            draft.PlaceBody(default);
            AssertPoint(hips.position, Vector3.Lerp(beneath, requested, HALF_WEIGHT));
            draft.PlaceBody(correction);

            Vector3 expected = Vector3.Lerp(beneath, requested + correction.WorldOffset, HALF_WEIGHT);
            Quaternion desired = Quaternion.AngleAxis(TURN_DEGREES + CORRECTION_DEGREES, Vector3.right) * _rig.RestRotationOf(CreatureBone.Hips);
            AssertPoint(hips.position, expected);
            AssertRotation(hips.rotation, Quaternion.Slerp(beneathRotation, desired, HALF_WEIGHT));
            AssertPoint(draft.BeneathPointOf(CreatureBone.Hips), beneath);
            Assert.That(draft.SampleOf(PosePart.Hips).LeanDegrees, Is.EqualTo(TURN_DEGREES));
            draft.PlaceBody(correction);
            AssertPoint(hips.position, expected);
            AssertRotation(hips.rotation, Quaternion.Slerp(beneathRotation, desired, HALF_WEIGHT));
        }

        [Test]
        public void OwnerCanUpdateAnchorsAfterPreparation_AndEachKeyKeepsItsOwnEditingOrigin()
        {
            PosePartMotion motion = ExternalMotion(PosePart.RightHand);
            PoseTrackDraftContext context = ContextOf(CreateTrack(motion), HALF_WEIGHT);
            SetEndpoints(context.AnchorPoints, PosePart.RightHand, Vector3.zero, Vector3.zero);
            PoseTrackDraft draft = new PoseTrackDraft(
                footReachDependency: _testComposition.Get<FootReach>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            );
            draft.Prepare(context);
            Vector3 from = new Vector3(4f, 5f, 6f);
            Vector3 to = new Vector3(7f, 8f, 9f);
            SetEndpoints(context.AnchorPoints, PosePart.RightHand, from, to);

            draft.PlaceLimbs();

            AssertPoint(Bone(CreatureBone.RightHand).position, Vector3.Lerp(from, to, HALF_WEIGHT));
            Assert.That(draft.TryGetPointSpace(motion, PoseTrackKey.From, out PoseAnchorSpace fromSpace), Is.True);
            Assert.That(draft.TryGetPointSpace(motion, PoseTrackKey.To, out PoseAnchorSpace toSpace), Is.True);
            Assert.That(draft.TryGetPointSpace(motion, PoseTrackKey.Arc, out PoseAnchorSpace arcSpace), Is.True);
            AssertPoint(fromSpace.PointOf(Vector3.zero), from);
            AssertPoint(toSpace.PointOf(Vector3.zero), to);
            AssertPoint(arcSpace.PointOf(Vector3.zero), Vector3.Lerp(from, to, HALF_WEIGHT));
            Vector3 offset = new Vector3(0.2f, 0.3f, 0.4f);
            AssertPoint(toSpace.AuthoredPointOf(to + offset), offset);
        }

        private PoseTrack CreateTrack(params PosePartMotion[] motions)
        {
            PoseTrack track = _poseTrackFactory.Create(new PoseTrackPhase("Transition", motions));
            _created.Add(track);

            return track;
        }

        private PoseTrackDraftContext ContextOf(PoseTrack track, float progress)
        {
            return new PoseTrackDraftContext
            {
                Track = track,
                FirstPhase = 0,
                SecondPhase = 0,
                PhaseShare = progress,
                Clocks = new PoseCycleTime(progress, progress),
                Frame = new PoseFrame(default, _rig, _body, 0f, 0f, 0f, null, _animation, movementStepDependency: _testComposition.Get<MovementStep>()),
                PoseRotation = Quaternion.identity,
                BodyWeight = FULL_WEIGHT,
                LegsWeight = FULL_WEIGHT,
                AnchorPoints = new PoseTrackAnchorPoints(poseTrackSamplerDependency: _poseTrackSampler)
            };
        }

        private Transform Bone(CreatureBone bone)
        {
            return _rig.BoneOf(bone);
        }

        private PosePartMotion ExternalMotion(PosePart part)
        {
            return new PosePartMotion(part, new PosePartKey(Vector3.zero))
                .FromAnchor(PoseAnchor.ExternalFrom).WithToAnchor(PoseAnchor.ExternalTo)
                .WithPointProgress(new PoseProgress(PoseProgressSource.Phase).WithCurve(PoseProgressCurve.Linear));
        }

        private void SetEndpoints(PoseTrackAnchorPoints points, PosePart part, Vector3 from, Vector3 to)
        {
            points.Set(part, PoseTrackKey.From, new PoseAnchorPoint(from, Vector3.forward));
            points.Set(part, PoseTrackKey.To, new PoseAnchorPoint(to, Vector3.forward));
        }

        private void AssertPoint(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(POSITION_TOLERANCE));
        }

        private void AssertRotation(Quaternion actual, Quaternion expected)
        {
            double dot = (double)actual.x * expected.x + (double)actual.y * expected.y + (double)actual.z * expected.z + (double)actual.w * expected.w;
            double sign = dot >= 0d ? 1d : -1d;
            double difference = System.Math.Max(System.Math.Abs(actual.x - expected.x * sign), System.Math.Abs(actual.y - expected.y * sign));
            difference = System.Math.Max(difference, System.Math.Abs(actual.z - expected.z * sign));
            difference = System.Math.Max(difference, System.Math.Abs(actual.w - expected.w * sign));
            Assert.That(difference, Is.LessThan(ROTATION_COMPONENT_TOLERANCE));
        }
    }
}
