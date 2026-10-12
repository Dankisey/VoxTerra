using _Project.Code.Client.Presentation.Characters.Poses;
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
        public void Phase_StartsAtTheFromKeyAndEndsAtTheToKey()
        {
            Vector3 from = new Vector3(0.2f, 1f, 0.3f);
            Vector3 to = new Vector3(-0.2f, 0.6f, 0.5f);
            PoseTrackPhase phase = PoseTrackPhase.Create(
                "Cut",
                PosePartMotion.Between(
                    PosePart.WeaponHand,
                    PosePartKey.At(from).WithWeapon(Vector3.up, 0f),
                    PosePartKey.At(to).WithWeapon(Vector3.forward, 0f)
                )
                    .WithArc(new Vector3(0f, 0.3f, 0f))
                    .WithTipArc(new Vector3(0f, 0.4f, 0f))
            );

            PosePartSample start = SampleOf(phase, 0f, PosePart.WeaponHand);
            PosePartSample end = SampleOf(phase, 1f, PosePart.WeaponHand);

            Assert.AreEqual(0f, math.distance(start.Point, (float3)from), TOLERANCE);
            Assert.AreEqual(0f, math.distance(end.Point, (float3)to), TOLERANCE);
            Assert.That(math.dot(start.WeaponDirection, math.up()), Is.GreaterThan(0.999f));
            Assert.That(math.dot(end.WeaponDirection, new float3(0f, 0f, 1f)), Is.GreaterThan(0.999f));
        }

        /// <remarks>Так у лука смешивается ось: кончик с той же дугой, что у кисти, даёт прямую смесь направлений.</remarks>
        [Test]
        public void TipArcEqualToHandArc_BlendsTheWeaponDirectionEvenly()
        {
            Vector3 arc = new Vector3(0.3f, 0.1f, -0.2f);
            Vector3 fromDirection = new Vector3(0.1f, 1f, 0f).normalized;
            Vector3 toDirection = new Vector3(-0.3f, 0.9f, 0.2f).normalized;
            PoseTrackPhase phase = PoseTrackPhase.Create(
                "Draw",
                PosePartMotion.Between(
                    PosePart.WeaponHand,
                    PosePartKey.At(new Vector3(0.2f, 1.3f, 0.4f)).WithWeapon(fromDirection, 0f),
                    PosePartKey.At(new Vector3(0.43f, 1.45f, 0.55f)).WithWeapon(toDirection, 0f)
                )
                    .WithArc(arc)
                    .WithTipArc(arc)
            );

            foreach (float share in _shares)
            {
                float3 expected = math.normalize(math.lerp((float3)fromDirection, (float3)toDirection, share));
                float3 actual = SampleOf(phase, share, PosePart.WeaponHand).WeaponDirection;

                Assert.AreEqual(0f, math.distance(expected, actual), TOLERANCE, "доля " + share);
            }
        }

        private static PosePartSample SampleOf(PoseTrackPhase phase, float share, PosePart part)
        {
            PosePartSample[] samples = new PosePartSample[PoseTrackSampler.PartCount];
            PoseTrackSampler.Sample(phase, share, samples);

            return samples[(int)part];
        }
    }
}
