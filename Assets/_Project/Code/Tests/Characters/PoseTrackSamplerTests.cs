using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class PoseTrackSamplerTests
    {
        private const float TOLERANCE = 1e-5f;
        private const float HALF = 0.5f;

        private static readonly float[] _shares = { 0f, 0.13f, 0.5f, 0.77f, 1f };

        [Test]
        public void HoldShare_KeepsTheStartKeyUntilTheHoldIsOver()
        {
            PoseTrackPhase phase = PoseTrackPhase.Create(
                "Hold",
                PosePartMotion.Between(PosePart.RightHand, PosePartKey.At(Vector3.zero), PosePartKey.At(Vector3.right))
            ).WithHoldShare(HALF);

            Assert.AreEqual(0f, SampleOf(phase, 0.4f, PosePart.RightHand).Point.x, TOLERANCE);
            Assert.AreEqual(HALF, SampleOf(phase, 0.75f, PosePart.RightHand).Point.x, TOLERANCE);
            Assert.AreEqual(1f, SampleOf(phase, 1f, PosePart.RightHand).Point.x, TOLERANCE);
        }

        [Test]
        public void Arc_BowsTheMiddleByHalfItsOffset()
        {
            PoseTrackPhase phase = PoseTrackPhase.Create(
                "Arc",
                PosePartMotion.Between(PosePart.LeftFoot, PosePartKey.At(Vector3.zero), PosePartKey.At(Vector3.forward))
                    .WithArc(Vector3.up)
            );
            float3 middle = SampleOf(phase, HALF, PosePart.LeftFoot).Point;

            Assert.AreEqual(0f, math.distance(middle, new float3(0f, HALF, HALF)), TOLERANCE);
        }

        [Test]
        public void PartsTheTrackDoesNotList_AreLeftToThePosesBelow()
        {
            PoseTrackPhase phase = PoseTrackPhase.Create("Head only", PosePartMotion.Still(PosePart.Head, PosePartKey.At(Vector3.zero)));
            PosePartSample[] samples = new PosePartSample[PoseTrackSampler.PartCount];

            PoseTrackSampler.Sample(phase, HALF, samples);

            for (int part = 0; part < samples.Length; part++)
                Assert.AreEqual(part == (int)PosePart.Head, samples[part].IsPosed, ((PosePart)part).ToString());
        }

        [Test]
        public void StrikePhase_WrittenAsATrack_SamplesLikeTheStrikeMotion()
        {
            StrikePose from = new StrikePose(new Vector3(-0.3f, 0.9f, 0.2f), new Vector3(-0.5f, -0.4f, 0.6f), -20f, 10f, -35f, 5f);
            StrikePose to = new StrikePose(new Vector3(0.5f, 1.6f, 0.4f), new Vector3(0.3f, 1f, 0.2f), 40f, -8f, 25f, -12f);
            Vector3 handArc = new Vector3(0.1f, 0.25f, 0.3f);
            Vector3 tipArc = new Vector3(0.6f, 0.4f, 0.9f);
            StrikePhaseMotion strike = new StrikePhaseMotion(from, to, handArc, tipArc, ease: 1.7f, holdShare: 0.2f);
            PoseTrackPhase track = PoseTrackPhase.Create(
                "Cut",
                PosePartMotion.Between(PosePart.WeaponHand, HandKeyOf(from), HandKeyOf(to))
                    .WithArc(handArc)
                    .WithTipArc(tipArc),
                PosePartMotion.Between(PosePart.Torso, TorsoKeyOf(from), TorsoKeyOf(to)),
                PosePartMotion.Between(PosePart.Head, HeadKeyOf(from), HeadKeyOf(to))
            ).WithEase(1.7f).WithHoldShare(0.2f);

            foreach (float share in _shares)
            {
                StrikeSample expected = StrikeMotion.EvaluatePhase(strike, share);
                PosePartSample hand = SampleOf(track, share, PosePart.WeaponHand);
                PosePartSample torso = SampleOf(track, share, PosePart.Torso);
                PosePartSample head = SampleOf(track, share, PosePart.Head);

                Assert.AreEqual(0f, math.distance(expected.Hand, hand.Point), TOLERANCE, "кисть на доле " + share);
                Assert.AreEqual(0f, math.distance(expected.BladeDirection, hand.WeaponDirection), TOLERANCE, "клинок на доле " + share);
                Assert.AreEqual(expected.BladeRoll, hand.WeaponRollDegrees, TOLERANCE, "крен на доле " + share);
                Assert.AreEqual(expected.Lean, torso.LeanDegrees, TOLERANCE, "наклон на доле " + share);
                Assert.AreEqual(expected.Twist, torso.TwistDegrees, TOLERANCE, "скрутка на доле " + share);
                Assert.AreEqual(expected.HeadPitch, head.LeanDegrees, TOLERANCE, "голова на доле " + share);
            }
        }

        /// <remarks>У лука ось смешивается прямо: кончик с дугой кисти даёт ту же смесь направлений.</remarks>
        [Test]
        public void BowPhase_WrittenAsATrack_SamplesLikeTheBowMotion()
        {
            BowPose from = new BowPose(new Vector3(0.2f, 1.3f, 0.4f), new Vector3(0.15f, 1.35f, 0.35f), new Vector3(0.1f, 1f, 0f), -5f, 2f, 10f, 3f);
            BowPose to = new BowPose(new Vector3(0.43f, 1.45f, 0.55f), new Vector3(0.4f, 1.5f, -0.1f), new Vector3(-0.3f, 0.9f, 0.2f), -10f, -6f, 80f, -4f);
            Vector3 bowHandArc = new Vector3(0.05f, 0.1f, 0.2f);
            Vector3 stringHandArc = new Vector3(0.2f, 0f, -0.1f);
            BowPhaseMotion bow = new BowPhaseMotion(from, to, bowHandArc, stringHandArc, 0.6f);
            PoseTrackPhase track = PoseTrackPhase.Create(
                "Draw",
                PosePartMotion.Between(PosePart.WeaponHand, BowHandKeyOf(from), BowHandKeyOf(to))
                    .WithArc(bowHandArc)
                    .WithTipArc(bowHandArc),
                PosePartMotion.Between(PosePart.FreeHand, PosePartKey.At(from.StringHand), PosePartKey.At(to.StringHand))
                    .WithArc(stringHandArc)
            ).WithEase(0.6f);

            foreach (float share in _shares)
            {
                BowSample expected = BowMotion.EvaluatePhase(bow, share);
                PosePartSample bowHand = SampleOf(track, share, PosePart.WeaponHand);
                PosePartSample stringHand = SampleOf(track, share, PosePart.FreeHand);

                Assert.AreEqual(0f, math.distance(expected.BowHand, bowHand.Point), TOLERANCE, "кисть с луком на доле " + share);
                Assert.AreEqual(0f, math.distance(expected.BowUp, bowHand.WeaponDirection), TOLERANCE, "ось лука на доле " + share);
                Assert.AreEqual(expected.BowRoll, bowHand.WeaponRollDegrees, TOLERANCE, "крен на доле " + share);
                Assert.AreEqual(0f, math.distance(expected.StringHand, stringHand.Point), TOLERANCE, "тянущая кисть на доле " + share);
            }
        }

        private static PosePartSample SampleOf(PoseTrackPhase phase, float share, PosePart part)
        {
            PosePartSample[] samples = new PosePartSample[PoseTrackSampler.PartCount];
            PoseTrackSampler.Sample(phase, share, samples);

            return samples[(int)part];
        }

        private static PosePartKey HandKeyOf(StrikePose pose)
        {
            return PosePartKey.At(pose.Hand).WithWeapon(pose.BladeDirection, pose.BladeRollDegrees);
        }

        private static PosePartKey TorsoKeyOf(StrikePose pose)
        {
            return PosePartKey.At(Vector3.zero).WithLean(pose.LeanDegrees).WithTwist(pose.TwistDegrees);
        }

        private static PosePartKey HeadKeyOf(StrikePose pose)
        {
            return PosePartKey.At(Vector3.zero).WithLean(pose.HeadPitchDegrees);
        }

        private static PosePartKey BowHandKeyOf(BowPose pose)
        {
            return PosePartKey.At(pose.BowHand).WithWeapon(pose.BowUp, pose.BowRollDegrees);
        }
    }
}
