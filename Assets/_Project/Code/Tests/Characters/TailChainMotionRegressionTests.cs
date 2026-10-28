using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Poses.Stands;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class TailChainMotionRegressionTests
    {
        private const float FRAME_SECONDS = 1f / 60f;
        private const int SETTLE_FRAMES = 240;
        private const float TOLERANCE = 0.01f;

        [Test]
        public void SeatStep_PreservesImmediateRootLiftAndDelaysTheChildSections()
        {
            using (HumanoidPoseStand stand = new HumanoidPoseStand(new PoseStandGround()))
            {
                TailMotion motion = new AuthoringComposition().Get<TailMotion>();
                TailAnimationSettings settings = new TailAnimationSettings();
                motion.Advance(settings, Quaternion.identity, stand.Pose.Feet, 0f, seatedWeight: 1f);

                Assert.That(Quaternion.Angle(Quaternion.identity, motion.TurnInBodyAxes), Is.EqualTo(settings.SeatedLiftDegrees).Within(TOLERANCE));
                Assert.That(Quaternion.Angle(Quaternion.identity, motion.MiddleTurnInBodyAxes), Is.Zero.Within(TOLERANCE));
                Assert.That(Quaternion.Angle(Quaternion.identity, motion.TipTurnInBodyAxes), Is.Zero.Within(TOLERANCE));

                motion.Advance(settings, Quaternion.identity, stand.Pose.Feet, FRAME_SECONDS, seatedWeight: 1f);

                float middleShare = LiftOf(motion.MiddleTurnInBodyAxes) / (settings.SeatedLiftDegrees * settings.MiddleTurnShare);
                float tipShare = LiftOf(motion.TipTurnInBodyAxes) / (settings.SeatedLiftDegrees * settings.TipTurnShare);

                Assert.That(tipShare, Is.GreaterThan(0f));
                Assert.That(middleShare, Is.GreaterThan(tipShare));
                Assert.That(middleShare, Is.LessThan(1f));
            }
        }

        [Test]
        public void ChildSections_SettleToTheirTurnSharesAndReturnWithoutAccumulating()
        {
            using (HumanoidPoseStand stand = new HumanoidPoseStand(new PoseStandGround()))
            {
                TailMotion motion = new AuthoringComposition().Get<TailMotion>();
                TailAnimationSettings settings = new TailAnimationSettings();

                Advance(motion, settings, stand, 1f);

                Assert.That(LiftOf(motion.MiddleTurnInBodyAxes), Is.EqualTo(settings.SeatedLiftDegrees * settings.MiddleTurnShare).Within(TOLERANCE));
                Assert.That(LiftOf(motion.TipTurnInBodyAxes), Is.EqualTo(settings.SeatedLiftDegrees * settings.TipTurnShare).Within(TOLERANCE));

                motion.Advance(settings, Quaternion.identity, stand.Pose.Feet, FRAME_SECONDS);

                Assert.That(LiftOf(motion.TurnInBodyAxes), Is.Zero.Within(TOLERANCE));
                Assert.That(LiftOf(motion.MiddleTurnInBodyAxes), Is.GreaterThan(0f));
                Assert.That(LiftOf(motion.TipTurnInBodyAxes), Is.GreaterThan(0f));

                Advance(motion, settings, stand, 0f);

                Assert.That(LiftOf(motion.MiddleTurnInBodyAxes), Is.Zero.Within(TOLERANCE));
                Assert.That(LiftOf(motion.TipTurnInBodyAxes), Is.Zero.Within(TOLERANCE));
            }
        }

        private void Advance(TailMotion motion, TailAnimationSettings settings, HumanoidPoseStand stand, float seatedWeight)
        {
            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
                motion.Advance(settings, Quaternion.identity, stand.Pose.Feet, FRAME_SECONDS, seatedWeight);
        }

        private float LiftOf(Quaternion turn)
        {
            Vector3 forward = turn * Vector3.forward;

            return Mathf.Asin(-forward.y) * Mathf.Rad2Deg;
        }
    }
}
