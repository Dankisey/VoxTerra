using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    public sealed class ActionTrackPoses
    {
        private const int BLADE_SAMPLE_STEPS = 14;
        private readonly ActionPoseTiming _actionPoseTiming;
        private readonly CharacterBodyVolume _characterBodyVolume;
        private readonly PoseTrackSampler _poseTrackSampler;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ActionTrackPoses()
        {
            _actionPoseTiming = _testComposition.Get<ActionPoseTiming>();
            _characterBodyVolume = _testComposition.Get<CharacterBodyVolume>();
            _poseTrackSampler = _testComposition.Get<PoseTrackSampler>();
        }

        public PoseTrackPhase StrikePhaseOf(PoseTrack track, CombatActionPhase phase)
        {
            Assert.That(track.TryGetPhase(_actionPoseTiming.StrikeTrackPhaseOf(phase), out PoseTrackPhase trackPhase), Is.True, track.name + ": missing phase " + phase);

            return trackPhase;
        }

        public PosePartSample[] SampleStrike(PoseTrack track, CombatActionPhase phase, float phaseShare)
        {
            PosePartSample[] samples = new PosePartSample[_poseTrackSampler.PartCount];
            _poseTrackSampler.Sample(StrikePhaseOf(track, phase), phaseShare, samples);

            return samples;
        }

        public BowSample SampleBow(PoseTrack track, CombatActionPhase phase, float phaseShare)
        {
            PosePartSample[] samples = new PosePartSample[_poseTrackSampler.PartCount];
            int phaseIndex = _actionPoseTiming.BowTrackPhaseOf(phase);

            Assert.That(track.TryGetPhase(phaseIndex, out PoseTrackPhase trackPhase), Is.True, track.name + ": missing phase " + phase);
            _poseTrackSampler.Sample(trackPhase, phaseShare, samples);

            return new BowSample(
                samples[(int)PosePart.WeaponHand],
                samples[(int)PosePart.FreeHand],
                samples[(int)PosePart.Torso],
                samples[(int)PosePart.Head]
            );
        }

        public bool TryGetDrivenFoot(PoseTrack track, out PosePart foot)
        {
            PosePartSample[] samples = SampleStrike(track, CombatActionPhase.Active, 0f);
            bool isLeft = samples[(int)PosePart.LeftFoot].IsPosed;
            bool isRight = samples[(int)PosePart.RightFoot].IsPosed;
            foot = isLeft ? PosePart.LeftFoot : PosePart.RightFoot;

            return isLeft || isRight;
        }

        public bool HasDrivenFoot(PoseTrack track)
        {
            return TryGetDrivenFoot(track, out _);
        }

        public bool PosesFreeHand(PoseTrack track)
        {
            return SampleStrike(track, CombatActionPhase.Active, 0f)[(int)PosePart.FreeHand].IsPosed;
        }

        public float3 TipOf(in PosePartSample hand)
        {
            return hand.Point + hand.WeaponDirection * PoseTrackSampler.WEAPON_TIP_DISTANCE;
        }

        public float StrikePenetration(PosePartSample[] samples, float scale, bool shouldCheckBlade)
        {
            PosePartSample hand = samples[(int)PosePart.WeaponHand];
            PosePartSample freeHand = samples[(int)PosePart.FreeHand];
            float depth = _characterBodyVolume.Penetration(hand.Point, CharacterBodyVolume.HAND_MARGIN, scale);

            if (freeHand.IsPosed)
                depth = math.max(depth, _characterBodyVolume.Penetration(freeHand.Point, CharacterBodyVolume.HAND_MARGIN, scale));

            if (shouldCheckBlade == false)
                return depth;

            float blade = _characterBodyVolume.SegmentPenetration(hand.Point, TipOf(hand), CharacterBodyVolume.BLADE_MARGIN, scale, BLADE_SAMPLE_STEPS);

            return math.max(depth, blade);
        }
    }
}
