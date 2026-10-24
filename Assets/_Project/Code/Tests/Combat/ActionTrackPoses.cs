using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Combat
{
    internal static class ActionTrackPoses
    {
        private const int BLADE_SAMPLE_STEPS = 14;

        public static PoseTrackPhase StrikePhaseOf(PoseTrack track, CombatActionPhase phase)
        {
            Assert.That(track.TryGetPhase(ActionPoseTiming.StrikeTrackPhaseOf(phase), out PoseTrackPhase trackPhase), Is.True, track.name + ": missing phase " + phase);

            return trackPhase;
        }

        public static PosePartSample[] SampleStrike(PoseTrack track, CombatActionPhase phase, float phaseShare)
        {
            PosePartSample[] samples = new PosePartSample[PoseTrackSampler.PartCount];
            PoseTrackSampler.Sample(StrikePhaseOf(track, phase), phaseShare, samples);

            return samples;
        }

        public static BowSample SampleBow(PoseTrack track, CombatActionPhase phase, float phaseShare)
        {
            PosePartSample[] samples = new PosePartSample[PoseTrackSampler.PartCount];
            int phaseIndex = ActionPoseTiming.BowTrackPhaseOf(phase);

            Assert.That(track.TryGetPhase(phaseIndex, out PoseTrackPhase trackPhase), Is.True, track.name + ": missing phase " + phase);
            PoseTrackSampler.Sample(trackPhase, phaseShare, samples);

            return BowSample.Of(
                samples[(int)PosePart.WeaponHand],
                samples[(int)PosePart.FreeHand],
                samples[(int)PosePart.Torso],
                samples[(int)PosePart.Head]
            );
        }

        public static bool TryGetDrivenFoot(PoseTrack track, out PosePart foot)
        {
            PosePartSample[] samples = SampleStrike(track, CombatActionPhase.Active, 0f);
            bool isLeft = samples[(int)PosePart.LeftFoot].IsPosed;
            bool isRight = samples[(int)PosePart.RightFoot].IsPosed;
            foot = isLeft ? PosePart.LeftFoot : PosePart.RightFoot;

            return isLeft || isRight;
        }

        public static bool HasDrivenFoot(PoseTrack track)
        {
            return TryGetDrivenFoot(track, out _);
        }

        public static bool PosesFreeHand(PoseTrack track)
        {
            return SampleStrike(track, CombatActionPhase.Active, 0f)[(int)PosePart.FreeHand].IsPosed;
        }

        public static float3 TipOf(in PosePartSample hand)
        {
            return hand.Point + hand.WeaponDirection * PoseTrackSampler.WEAPON_TIP_DISTANCE;
        }

        public static float StrikePenetration(PosePartSample[] samples, float scale, bool shouldCheckBlade)
        {
            PosePartSample hand = samples[(int)PosePart.WeaponHand];
            PosePartSample freeHand = samples[(int)PosePart.FreeHand];
            float depth = CharacterBodyVolume.Penetration(hand.Point, CharacterBodyVolume.HAND_MARGIN, scale);

            if (freeHand.IsPosed)
                depth = math.max(depth, CharacterBodyVolume.Penetration(freeHand.Point, CharacterBodyVolume.HAND_MARGIN, scale));

            if (shouldCheckBlade == false)
                return depth;

            float blade = CharacterBodyVolume.SegmentPenetration(hand.Point, TipOf(hand), CharacterBodyVolume.BLADE_MARGIN, scale, BLADE_SAMPLE_STEPS);

            return math.max(depth, blade);
        }
    }
}
