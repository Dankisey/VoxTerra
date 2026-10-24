using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class PoseCycleSamplerTests
    {
        private const float TOLERANCE = 1e-5f;
        private readonly List<PoseTrack> _tracks = new List<PoseTrack>();
        private readonly PoseTrackFactory _poseTrackFactory;
        private readonly PoseTrackSampler _poseTrackSampler;
        private readonly PoseTrackValidator _poseTrackValidator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PoseCycleSamplerTests()
        {
            _poseTrackFactory = _testComposition.Get<PoseTrackFactory>();
            _poseTrackSampler = _testComposition.Get<PoseTrackSampler>();
            _poseTrackValidator = _testComposition.Get<PoseTrackValidator>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (PoseTrack track in _tracks)
                Object.DestroyImmediate(track);

            _tracks.Clear();
        }

        [TestCase(0.25f, 2f)]
        [TestCase(0.75f, -0.6f)]
        public void Cycle_UsesDifferentAmplitudesForTheTwoHalfWaves(float phase, float expected)
        {
            PosePartMotion motion = new PosePartMotion(PosePart.RightHand, new PosePartKey(Vector3.zero))
                .WithPointCycles(new PosePointCycle(Vector3.forward * 2f).WithNegativeAmplitude(Vector3.forward * 0.6f));
            PosePartSample sample = Sample(motion, new PoseCycleTime(phase, 0f));

            Assert.AreEqual(expected, sample.Point.z, TOLERANCE);
        }

        [TestCase(0.05f, 2f)]
        [TestCase(0.15f, -0.6f)]
        [TestCase(0.2f, 0f)]
        [TestCase(0.6f, 0f)]
        [TestCase(1.05f, 2f)]
        public void Pulse_IsAWholeWaveInsideItsShare_AndRestsForTheRestOfTheCycle(float phase, float expected)
        {
            PosePartMotion motion = new PosePartMotion(PosePart.RightHand, new PosePartKey(Vector3.zero))
                .WithPointCycles(new PosePointCycle(Vector3.forward * 2f).WithNegativeAmplitude(Vector3.forward * 0.6f).WithPulse(0.2f));
            PosePartSample sample = Sample(motion, new PoseCycleTime(phase, 0f));

            Assert.AreEqual(expected, sample.Point.z, TOLERANCE);
        }

        [Test]
        public void Pulse_IsShiftedAlongTheCycleByItsOffset()
        {
            PosePartMotion motion = new PosePartMotion(PosePart.Hips, new PosePartKey(Vector3.zero))
                .WithAngleCycles(new PoseAngleCycle(PoseAngleChannel.Lean, 10f).WithPulse(0.2f).WithOffset(-0.5f));

            Assert.AreEqual(0f, Sample(motion, new PoseCycleTime(0.05f, 0f)).LeanDegrees, TOLERANCE, "pulse stays silent before its phase");
            Assert.AreEqual(10f, Sample(motion, new PoseCycleTime(0.55f, 0f)).LeanDegrees, TOLERANCE);
        }

        [Test]
        public void Cycle_HasOneBaseKeyInsteadOfAnUnusedToKeyOrEase()
        {
            PosePartMotion motion = new PosePartMotion(PosePart.LeftHand, new PosePartKey(Vector3.one), new PosePartKey(Vector3.one * 99f))
                .WithArc(Vector3.one * 99f).WithPointCycles(new PosePointCycle(Vector3.right).WithWave(PoseCycleWave.Cosine));
            PoseTrackPhase phase = new PoseTrackPhase("Cycle", motion).WithCycle().WithHoldShare(0.8f).WithEase(4f);
            PosePartSample[] samples = new PosePartSample[_poseTrackSampler.PartCount];
            _poseTrackSampler.Sample(phase, 0.95f, new PoseCycleTime(0f, 0f), samples);

            Assert.AreEqual(2f, samples[(int)PosePart.LeftHand].Point.x, TOLERANCE);
            Assert.AreEqual(1f, samples[(int)PosePart.LeftHand].Point.y, TOLERANCE);
        }

        [Test]
        public void SecondaryClock_DrivesWorldBobbingWithoutMovingTheAuthoredPoint()
        {
            PosePartMotion motion = new PosePartMotion(PosePart.Hips, new PosePartKey(Vector3.one))
                .WithPointCycles(new PosePointCycle(Vector3.up * 0.04f).WithClock(PoseCycleClock.Secondary).InWorld(PoseCycleWeight.Legs));
            PosePartSample sample = Sample(motion, new PoseCycleTime(0.8f, 0.25f));

            Assert.AreEqual(1f, sample.Point.y, TOLERANCE);
            Assert.AreEqual(0.04f, sample.WorldLegsAddition.y, TOLERANCE);
            Assert.AreEqual(0f, sample.WorldPointAddition.y, TOLERANCE);
        }

        [Test]
        public void KickRotation_CanLagThePointByAQuarterCycle()
        {
            PosePartMotion motion = new PosePartMotion(PosePart.LeftFoot, new PosePartKey(Vector3.zero).WithLean(45f))
                .WithPointCycles(new PosePointCycle(Vector3.forward * 0.15f).WithFrequency(2f))
                .WithAngleCycles(new PoseAngleCycle(PoseAngleChannel.Lean, 30f).WithFrequency(2f).WithOffset(-0.25f));
            PosePartSample sample = Sample(motion, new PoseCycleTime(0f, 0f));

            Assert.AreEqual(0f, sample.Point.z, TOLERANCE);
            Assert.AreEqual(15f, sample.LeanDegrees, TOLERANCE);
        }

        [TestCase(0f, 0f, 1f)]
        [TestCase(0.3f, 0.3f, 0.7f)]
        [TestCase(1f, 1f, 0f)]
        public void Blend_FadesPartsMissingFromTheOtherPose(float share, float expectedSecond, float expectedFirst)
        {
            PosePartSample[] first = Samples(new PosePartMotion(PosePart.LeftHand, new PosePartKey(Vector3.one)));
            PosePartSample[] second = Samples(new PosePartMotion(PosePart.RightHand, new PosePartKey(Vector3.one)));
            PosePartSample[] output = new PosePartSample[_poseTrackSampler.PartCount];
            _poseTrackSampler.Blend(first, second, share, output);

            Assert.AreEqual(expectedFirst, output[(int)PosePart.LeftHand].PartWeight, TOLERANCE);
            Assert.AreEqual(expectedSecond, output[(int)PosePart.RightHand].PartWeight, TOLERANCE);
        }

        [Test]
        public void Blend_MixesNumericGeometryAndKeepsTheExactSecondEndpoint()
        {
            PosePartMotion from = new PosePartMotion(PosePart.RightHand, new PosePartKey(Vector3.zero)).WithReach(PoseReachMode.Target, 0.4f).WithLeanInput(1f);
            PosePartMotion to = new PosePartMotion(PosePart.RightHand, new PosePartKey(Vector3.one)).WithReach(PoseReachMode.Target, 1f).WithLeanInput(0.4f);
            PosePartSample[] output = new PosePartSample[_poseTrackSampler.PartCount];
            _poseTrackSampler.Blend(Samples(from), Samples(to), 0.5f, output);
            PosePartSample middle = output[(int)PosePart.RightHand];

            Assert.AreEqual(0.7f, middle.Geometry.ReachDistance, TOLERANCE);
            Assert.AreEqual(0.7f, middle.Geometry.LeanInputShare, TOLERANCE);
            _poseTrackSampler.Blend(Samples(from), Samples(to), 1f, output);
            Assert.AreSame(to, output[(int)PosePart.RightHand].Motion);
            Assert.AreEqual(1f, output[(int)PosePart.RightHand].Geometry.ReachDistance);
        }

        [Test]
        public void BlendValidator_RejectsDifferentAnchorAndFrameContracts()
        {
            PosePartMotion from = new PosePartMotion(PosePart.RightHand, new PosePartKey(Vector3.zero));
            PosePartMotion to = new PosePartMotion(PosePart.RightHand, new PosePartKey(Vector3.zero)).FromAnchor(PoseAnchor.Shoulder, PosePointFrame.Body);
            PoseTrack track = _poseTrackFactory.Create(new PoseTrackPhase("A", from), new PoseTrackPhase("B", to));
            _tracks.Add(track);
            List<string> problems = new List<string>();
            _poseTrackValidator.AddBlendProblemsOf(track, 0, 1, problems);

            Assert.AreEqual(1, problems.Count);
        }

        [Test]
        public void CycleValidator_RejectsNonFiniteAmplitudeInsteadOfSpreadingItThroughTheRig()
        {
            PosePartMotion motion = new PosePartMotion(PosePart.Head, new PosePartKey(Vector3.zero))
                .WithAngleCycles(new PoseAngleCycle(PoseAngleChannel.Lean, float.NaN));
            PoseTrack track = _poseTrackFactory.Create(new PoseTrackPhase("Bad cycle", motion).WithCycle());
            _tracks.Add(track);
            List<string> problems = new List<string>();
            _poseTrackValidator.AddProblemsOf(track, problems);

            Assert.AreEqual(1, problems.Count);
        }

        [Test]
        public void CycleValidator_RejectsAPulseWithoutAShareOfTheCycle()
        {
            PosePartMotion motion = new PosePartMotion(PosePart.Head, new PosePartKey(Vector3.zero))
                .WithPointCycles(new PosePointCycle(Vector3.up).WithPulse(0f));
            PoseTrack track = _poseTrackFactory.Create(new PoseTrackPhase("Bad pulse", motion).WithCycle());
            _tracks.Add(track);
            List<string> problems = new List<string>();
            _poseTrackValidator.AddProblemsOf(track, problems);

            Assert.AreEqual(1, problems.Count);
        }

        private PosePartSample Sample(PosePartMotion motion, in PoseCycleTime clocks)
        {
            PosePartSample[] samples = new PosePartSample[_testComposition.Get<PoseTrackSampler>().PartCount];
            _testComposition.Get<PoseTrackSampler>().Sample(new PoseTrackPhase("Cycle", motion).WithCycle(), 0f, clocks, samples);

            return samples[(int)motion.Part];
        }

        private PosePartSample[] Samples(PosePartMotion motion)
        {
            PosePartSample[] samples = new PosePartSample[_testComposition.Get<PoseTrackSampler>().PartCount];
            _testComposition.Get<PoseTrackSampler>().Sample(new PoseTrackPhase("Pose", motion), 0f, samples);

            return samples;
        }
    }
}
