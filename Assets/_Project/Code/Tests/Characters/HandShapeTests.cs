using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Hands;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class HandShapeTests
    {
        private const float ANGLE_TOLERANCE = 0.01f;
        private const float MIRROR_TOLERANCE = 0.002f;
        private const float MIN_CURL_SHIFT = 0.02f;
        private const float FULL_BLEND_SECONDS = 1f;
        private const int SETTLE_TICKS = 30;
        private const ushort KATANA_WEAPON_ID = 1;

        private readonly MovementBody _shape = new MovementBody
        {
            Radius = MovementTestWorld.CHARACTER_RADIUS,
            Height = MovementTestWorld.CHARACTER_HEIGHT
        };

        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        private HandShapeSettings _settings;
        private MovementTestWorld _world;
        private HumanoidPoseStand _stand;

        [SetUp]
        public void SetUp()
        {
            CharacterAnimationSettings animation = _contentFinder.LoadGameplayAssets().CharacterAnimation;
            Assert.IsNotNull(animation, "GameplayAssets has no character animation");

            _settings = animation.Body.HandShapes;
            _world = new MovementTestWorld();
            _stand = new HumanoidPoseStand(_world);
        }

        [TearDown]
        public void TearDown()
        {
            _stand?.Dispose();
            _world?.Dispose();
        }

        [Test]
        public void Blend_StartsRelaxedAndReachesTheTargetShapeInBlendSeconds()
        {
            HandShapeBlend blend = new HandShapeBlend();

            blend.Advance(HandShape.Relaxed, 0f, _settings);
            AssertAngles(_settings.AnglesOf(HandShape.Relaxed), blend);

            blend.Advance(HandShape.Fist, _settings.BlendSeconds * 0.5f, _settings);
            Vector3 relaxed = _settings.AnglesOf(HandShape.Relaxed).Index;
            Vector3 fist = _settings.AnglesOf(HandShape.Fist).Index;
            Assert.AreEqual(Vector3.Lerp(relaxed, fist, 0.5f).x, blend.Index.x, ANGLE_TOLERANCE, "Halfway blend is not halfway");

            blend.Advance(HandShape.Fist, _settings.BlendSeconds * 0.5f, _settings);
            AssertAngles(_settings.AnglesOf(HandShape.Fist), blend);
        }

        [Test]
        public void Blend_ChangingTargetMidwayEndsExactlyOnTheNewShape()
        {
            HandShapeBlend blend = new HandShapeBlend();

            blend.Advance(HandShape.Fist, _settings.BlendSeconds * 0.5f, _settings);
            blend.Advance(HandShape.Open, _settings.BlendSeconds * 0.5f, _settings);
            blend.Advance(HandShape.Open, _settings.BlendSeconds, _settings);

            AssertAngles(_settings.AnglesOf(HandShape.Open), blend);
        }

        [Test]
        public void StandingStill_HandsAreRelaxed()
        {
            _stand.RunTicks(SETTLE_TICKS, StandStill, null);

            AssertBothHands(HandShape.Relaxed);
        }

        [Test]
        public void InTheAir_HandsAreOpen()
        {
            _stand.RunTicks(
                SETTLE_TICKS,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    StandStill(tick, ref input);
                    input.IsGrounded = false;
                },
                null
            );

            AssertBothHands(HandShape.Open);
        }

        [Test]
        public void StaggerSeat_HandsAreOpenOnTheGround()
        {
            _stand.RunTicks(
                SETTLE_TICKS,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    StandStill(tick, ref input);
                    input.Action.IsCombatMode = true;
                    input.Action.EquippedWeaponId = KATANA_WEAPON_ID;
                    input.Action.State.PhaseIndex = (byte)CombatActionPhase.Stagger;
                    input.IsStaggered = true;
                },
                null
            );

            Assert.IsTrue(_stand.Pose.StaggerSeat.IsSupportingGround, "Character does not lean on the ground");
            AssertBothHands(HandShape.Open);
        }

        [Test]
        public void Fist_CurlsFingersTowardThePalmOnBothHandsAlike()
        {
            CreatureRigView rig = _stand.Root.GetComponent<CreatureRigView>();
            Vector3 leftOpen = FingertipAfter(rig, HandShape.Open, CreatureBone.LeftIndexDistal);
            Vector3 rightOpen = FingertipAfter(rig, HandShape.Open, CreatureBone.RightIndexDistal);
            Vector3 leftFist = FingertipAfter(rig, HandShape.Fist, CreatureBone.LeftIndexDistal);
            Vector3 rightFist = FingertipAfter(rig, HandShape.Fist, CreatureBone.RightIndexDistal);

            Assert.Greater(leftFist.x - leftOpen.x, MIN_CURL_SHIFT, "Left fingers do not curl toward the body");
            Assert.Less(rightFist.x - rightOpen.x, -MIN_CURL_SHIFT, "Right fingers do not curl toward the body");
            Assert.AreEqual(-leftFist.x, rightFist.x, MIRROR_TOLERANCE, "Hands do not mirror across the body");
            Assert.AreEqual(leftFist.y, rightFist.y, MIRROR_TOLERANCE, "Hands do not mirror in height");
            Assert.AreEqual(leftFist.z, rightFist.z, MIRROR_TOLERANCE, "Hands do not mirror front to back");
        }

        [Test]
        public void Layer_LeavesBonesOutsideTheFingersAlone()
        {
            Assert.IsFalse(_stand.Pose.HandShapeLayer.TryGetTarget(CreatureBone.LeftHand, _stand.PreviewFrame, out BoneTarget _));
            Assert.IsFalse(_stand.Pose.HandShapeLayer.TryGetTarget(CreatureBone.Hips, _stand.PreviewFrame, out BoneTarget _));
        }

        private Vector3 FingertipAfter(CreatureRigView rig, HandShape shape, CreatureBone fingertip)
        {
            HumanoidPose pose = _stand.Pose;
            PoseComposer composer = new PoseComposer(boneBlenderDependency: _testComposition.Get<BoneBlender>());

            _testComposition.Get<RigRest>().Place(rig);
            pose.HandShapes.Advance(shape, shape, FULL_BLEND_SECONDS, _settings);
            composer.Compose(new IPoseLayer[] { pose.HandShapeLayer }, _stand.PreviewFrame, CreatureBone.RightHand);

            return _stand.Root.transform.InverseTransformPoint(rig.BoneOf(fingertip).position);
        }

        private void StandStill(uint tick, ref HumanoidPoseInput input)
        {
            input.RootPosition = new GroundPositionFinder().At(0.5f, 0.5f);
            input.RootRotation = Quaternion.identity;
            input.IsGrounded = true;
            input.IsSwimming = false;
            input.Shape = _shape;
            input.IsStaggered = false;
            input.IsDead = false;
            input.Action = default(HumanoidActionInput);
        }

        private void AssertBothHands(HandShape shape)
        {
            AssertAngles(_settings.AnglesOf(shape), _stand.Pose.HandShapes.Left);
            AssertAngles(_settings.AnglesOf(shape), _stand.Pose.HandShapes.Right);
        }

        private void AssertAngles(HandShapeAngles expected, HandShapeBlend actual)
        {
            AssertVector(expected.Index, actual.Index, "index");
            AssertVector(expected.Middle, actual.Middle, "middle");
            AssertVector(expected.Little, actual.Little, "little");
            AssertVector(expected.Thumb, actual.Thumb, "thumb");
        }

        private void AssertVector(Vector3 expected, Vector3 actual, string finger)
        {
            Assert.LessOrEqual(Vector3.Distance(expected, actual), ANGLE_TOLERANCE, $"{finger}: expected {expected}, was {actual}");
        }
    }
}
