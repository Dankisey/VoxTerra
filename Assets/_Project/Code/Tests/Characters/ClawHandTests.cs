using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Hands;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class ClawHandTests
    {
        private const byte WOLF_RACE_ID = 3;
        private const int WOLF_CLAW_COUNT = 8;
        private const float SHARE_TOLERANCE = 0.0001f;
        private const float ANGLE_TOLERANCE = 0.05f;
        private const float POSITION_TOLERANCE = 0.0001f;
        private const float FULL_BLEND_SECONDS = 1f;
        private const float STEP_SECONDS = 0.01f;

        private readonly Vector3 _leftWolfThumbTurn = new Vector3(25f, 0f, 20f);
        private readonly Vector3 _rightWolfThumbTurn = new Vector3(25f, 0f, -20f);
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        private CharacterAnimationSettings _animation;
        private ClawSettings _settings;
        private MovementTestWorld _world;
        private HumanoidPoseStand _stand;

        [SetUp]
        public void SetUp()
        {
            _animation = _contentFinder.LoadGameplayAssets().CharacterAnimation;
            Assert.IsNotNull(_animation, "GameplayAssets has no character animation");

            _settings = _animation.Body.Claws;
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
        public void Claws_RestAtTheRestSize_AndReachFullSizeWithinDrawSecondsOfAnAction()
        {
            ClawMotion claws = new ClawMotion();

            claws.Advance(false, STEP_SECONDS, _settings);
            Assert.AreEqual(_settings.RestSize, claws.SizeOf(_settings), SHARE_TOLERANCE, "Idle claws are not at the rest size");

            claws.Advance(true, _settings.DrawSeconds, _settings);
            Assert.AreEqual(1f, claws.SizeOf(_settings), SHARE_TOLERANCE, "Claws are not out within the draw time");
        }

        [Test]
        public void Claws_StayOutThroughTheHold_ThenShrinkBackWithinSheathSeconds()
        {
            ClawMotion claws = new ClawMotion();
            claws.Advance(true, _settings.DrawSeconds, _settings);

            AdvanceIdle(claws, _settings.HoldSeconds - STEP_SECONDS);
            Assert.AreEqual(1f, claws.OutShare, SHARE_TOLERANCE, "Claws went in before the hold ended");

            AdvanceIdle(claws, STEP_SECONDS + _settings.SheathSeconds + STEP_SECONDS);
            Assert.AreEqual(0f, claws.OutShare, SHARE_TOLERANCE, "Claws did not go back in after the hold");
        }

        [Test]
        public void ThumbTurn_TurnsTheThumbRootInItsOwnAxes_AndTheTipFollowsRigidly()
        {
            CreatureRigView rig = _stand.Root.GetComponent<CreatureRigView>();
            rig.Hands.Clear();
            ComposeFist(rig);
            Quaternion rootBefore = rig.BoneOf(CreatureBone.LeftThumbProximal).rotation;
            Quaternion tipBefore = rig.BoneOf(CreatureBone.LeftThumbDistal).rotation;

            rig.Hands.SetThumbTurn(true, _leftWolfThumbTurn);
            ComposeFist(rig);
            Quaternion rootAfter = rig.BoneOf(CreatureBone.LeftThumbProximal).rotation;
            Quaternion tipAfter = rig.BoneOf(CreatureBone.LeftThumbDistal).rotation;

            Quaternion expectedRoot = rootBefore * Quaternion.Euler(_leftWolfThumbTurn);
            Quaternion tipFromRootBefore = Quaternion.Inverse(rootBefore) * tipBefore;
            Quaternion tipFromRootAfter = Quaternion.Inverse(rootAfter) * tipAfter;
            Assert.Less(Quaternion.Angle(expectedRoot, rootAfter), ANGLE_TOLERANCE, "Thumb root is not turned in its own axes");
            Assert.Less(Quaternion.Angle(tipFromRootBefore, tipFromRootAfter), ANGLE_TOLERANCE, "Thumb tip does not follow its root rigidly");
        }

        [Test]
        public void WolfBody_GetsAClawOnEveryFinger_AndMirroredThumbTurns()
        {
            _stand.AssembleBody(new AppearanceSet(WOLF_RACE_ID));
            CreatureRigView rig = _stand.Root.GetComponent<CreatureRigView>();

            Assert.AreEqual(WOLF_CLAW_COUNT, rig.Hands.ClawCount);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(_leftWolfThumbTurn), rig.Hands.LeftThumbTurn), ANGLE_TOLERANCE);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(_rightWolfThumbTurn), rig.Hands.RightThumbTurn), ANGLE_TOLERANCE);
        }

        [Test]
        public void WolfClaws_HaveTheirPivotAtTheCenterOfTheClawBase_SoTheyGrowFromTheFingerTip()
        {
            CharacterPartCatalog catalog = _contentFinder.LoadGameplayAssets().CharacterCatalog;
            Assert.IsTrue(catalog.TryGetRace(WOLF_RACE_ID, out CharacterRace wolf), "The wolf race is missing");

            AssertClawPivots(catalog, wolf.HandLeftPart);
            AssertClawPivots(catalog, wolf.HandRightPart);
        }

        private void AssertClawPivots(CharacterPartCatalog catalog, byte handId)
        {
            Assert.IsTrue(catalog.TryGetPart(handId, out CharacterPart hand), "Hand part " + handId + " is missing");
            int claws = 0;

            foreach (CharacterPartPiece piece in hand.Pieces)
            {
                if (piece.IsClaw == false)
                    continue;

                Bounds bounds = piece.Mesh.bounds;
                claws++;
                Assert.AreEqual(0f, bounds.max.y, POSITION_TOLERANCE, piece.Name + ": the base is not at the pivot height");
                Assert.AreEqual(0f, bounds.center.x, POSITION_TOLERANCE, piece.Name + ": the pivot is off the claw width");
                Assert.AreEqual(0f, bounds.center.z, POSITION_TOLERANCE, piece.Name + ": the pivot is off the claw depth");
            }

            Assert.AreEqual(WOLF_CLAW_COUNT / 2, claws, hand.Name);
        }

        private void ComposeFist(CreatureRigView rig)
        {
            HumanoidPose pose = _stand.Pose;
            PoseComposer composer = new PoseComposer(boneBlenderDependency: _testComposition.Get<BoneBlender>());

            _testComposition.Get<RigRest>().Place(rig);
            pose.HandShapes.Advance(HandShape.Fist, HandShape.Fist, FULL_BLEND_SECONDS, _animation.Body.HandShapes);
            composer.Compose(new IPoseLayer[] { pose.HandShapeLayer }, _stand.PreviewFrame, CreatureBone.RightHand);
        }

        private void AdvanceIdle(ClawMotion claws, float seconds)
        {
            for (float passed = 0f; passed < seconds - SHARE_TOLERANCE; passed += STEP_SECONDS)
                claws.Advance(false, Mathf.Min(STEP_SECONDS, seconds - passed), _settings);
        }
    }
}
