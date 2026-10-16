using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Поза удара или лука на доле фазы действия — так, как её выбирает игра, — и геометрия клинка для проверок.</summary>
    internal static class ActionTrackPoses
    {
        /// <summary>Сколько точек клинка проверяется на заход в тело.</summary>
        private const int BLADE_STEPS = 14;

        public static PoseTrackPhase StrikePhaseOf(PoseTrack track, CombatActionPhase phase)
        {
            Assert.That(track.TryGetPhase(ActionMotionFinder.StrikeTrackPhaseOf(phase), out PoseTrackPhase trackPhase), Is.True, track.name + ": нет фазы " + phase);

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
            int phaseIndex = ActionMotionFinder.BowTrackPhaseOf(phase);

            Assert.That(track.TryGetPhase(phaseIndex, out PoseTrackPhase trackPhase), Is.True, track.name + ": нет фазы " + phase);
            PoseTrackSampler.Sample(trackPhase, phaseShare, samples);

            return BowSample.Of(
                samples[(int)PosePart.WeaponHand],
                samples[(int)PosePart.FreeHand],
                samples[(int)PosePart.Torso],
                samples[(int)PosePart.Head]
            );
        }

        /// <summary>Стопа, которую забирает удар, если забирает.</summary>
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

        /// <summary>Кончик клинка: им же меряется досягаемость удара.</summary>
        public static float3 TipOf(in PosePartSample hand)
        {
            return hand.Point + hand.WeaponDirection * PoseTrackSampler.WEAPON_TIP_DISTANCE;
        }

        /// <summary>Ноль — кисти и клинок не заходят в тело.</summary>
        /// <param name="withBlade">
        /// У телесной позы клинок в ножнах: отрезка на экране нет, и запрещать по нему точки кисти значит
        /// запрещать законные позы.
        /// </param>
        public static float StrikePenetration(PosePartSample[] samples, float scale, bool withBlade)
        {
            PosePartSample hand = samples[(int)PosePart.WeaponHand];
            PosePartSample freeHand = samples[(int)PosePart.FreeHand];
            float depth = CharacterBodyVolume.Penetration(hand.Point, CharacterBodyVolume.HAND_MARGIN, scale);

            // Свободная кисть проверяется, только пока её ведёт поза: иначе её точка в позе ничего не значит.
            if (freeHand.IsPosed)
                depth = math.max(depth, CharacterBodyVolume.Penetration(freeHand.Point, CharacterBodyVolume.HAND_MARGIN, scale));

            if (withBlade == false)
                return depth;

            // Весь отрезок, а не концы: сквозь голову проходила середина клинка.
            float blade = CharacterBodyVolume.SegmentPenetration(hand.Point, TipOf(hand), CharacterBodyVolume.BLADE_MARGIN, scale, BLADE_STEPS);

            return math.max(depth, blade);
        }
    }
}
