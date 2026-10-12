using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Перенос ударов и лука в дорожки не меняет ни одной точки: дорожка на каждой доле фазы равна прежнему движению.</summary>
    [TestFixture]
    public sealed class ActionTrackTransferTests
    {
        private const string ANIMATIONS_FOLDER = "Assets/_Project/Settings/Combat/Animations";
        private const float TOLERANCE = 1e-5f;
        private const int STRIKE_ANIMATION_COUNT = 12;

        private static readonly CombatActionPhase[] _phases =
        {
            CombatActionPhase.Windup,
            CombatActionPhase.Active,
            CombatActionPhase.Recovery,
            CombatActionPhase.Finish
        };

        private static readonly CombatActionPhase[] _bowPhases =
        {
            CombatActionPhase.Draw,
            CombatActionPhase.Hold,
            CombatActionPhase.Release,
            CombatActionPhase.Recovery
        };

        private static readonly float[] _shares = { 0f, 0.1f, 0.33f, 0.5f, 0.71f, 0.9f, 1f };

        [Test]
        public void EveryStrikeTrack_SamplesLikeItsFormerMotion()
        {
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(StrikeAnimation), new[] { ANIMATIONS_FOLDER });

            Assert.AreEqual(STRIKE_ANIMATION_COUNT, guids.Length, "число ударов");

            foreach (string guid in guids)
            {
                StrikeAnimation strike = AssetDatabase.LoadAssetAtPath<StrikeAnimation>(AssetDatabase.GUIDToAssetPath(guid));

                Assert.IsNotNull(strike.Track, strike.name + ": удар без дорожки");

                foreach (CombatActionPhase phase in _phases)
                {
                    foreach (float share in _shares)
                        AssertSameSample(strike, phase, share);
                }
            }
        }

        [Test]
        public void EveryBowTrack_SamplesLikeItsFormerMotion()
        {
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(BowAnimation), new[] { ANIMATIONS_FOLDER });

            Assert.IsNotEmpty(guids, "луков нет");

            foreach (string guid in guids)
            {
                BowAnimation bow = AssetDatabase.LoadAssetAtPath<BowAnimation>(AssetDatabase.GUIDToAssetPath(guid));

                Assert.IsNotNull(bow.Track, bow.name + ": лук без дорожки");

                foreach (CombatActionPhase phase in _bowPhases)
                {
                    foreach (float share in _shares)
                        AssertSameBow(bow, phase, share);
                }
            }
        }

        private static void AssertSameBow(BowAnimation bow, CombatActionPhase phase, float share)
        {
            BowSample expected = BowMotion.Evaluate(bow.Motion, phase, share);
            PosePartSample[] samples = new PosePartSample[PoseTrackSampler.PartCount];
            string where = $"{bow.name} {phase} {share}";

            Assert.IsTrue(bow.Track.TryGetPhase(ActionMotionFinder.BowTrackPhaseOf(phase), out PoseTrackPhase trackPhase), where);
            PoseTrackSampler.Sample(trackPhase, share, samples);

            PosePartSample bowHand = samples[(int)PosePart.WeaponHand];
            PosePartSample stringHand = samples[(int)PosePart.FreeHand];
            PosePartSample torso = samples[(int)PosePart.Torso];
            PosePartSample head = samples[(int)PosePart.Head];
            BowSample actual = BowSample.Of(bowHand, stringHand, torso, head);

            Assert.AreEqual(0f, math.distance(expected.BowHand, actual.BowHand), TOLERANCE, where + " кисть с луком");
            Assert.AreEqual(0f, math.distance(expected.StringHand, actual.StringHand), TOLERANCE, where + " тянущая кисть");
            Assert.AreEqual(0f, math.distance(expected.BowUp, actual.BowUp), TOLERANCE, where + " ось лука");
            Assert.AreEqual(expected.BowRoll, actual.BowRoll, TOLERANCE, where + " крен");
            Assert.AreEqual(expected.Lean, actual.Lean, TOLERANCE, where + " наклон");
            Assert.AreEqual(expected.Twist, actual.Twist, TOLERANCE, where + " скрутка");
            Assert.AreEqual(expected.HeadPitch, actual.HeadPitch, TOLERANCE, where + " голова");
            Assert.AreEqual(PoseSpace.Aim, bowHand.Space, where + " лук в прицеле");
            Assert.AreEqual(PoseSpace.Aim, stringHand.Space, where + " тетива в прицеле");
            Assert.AreEqual(PoseSpace.Aim, torso.Space, where + " корпус в прицеле");
            Assert.AreEqual(PoseSpace.Look, head.Space, where + " голова следит за взглядом");
        }

        private static void AssertSameSample(StrikeAnimation strike, CombatActionPhase phase, float share)
        {
            StrikeMotionData motion = strike.Motion;
            StrikeSample expected = StrikeMotion.Evaluate(motion, phase, share);
            PosePartSample[] samples = new PosePartSample[PoseTrackSampler.PartCount];
            string where = $"{strike.name} {phase} {share}";

            Assert.IsTrue(strike.Track.TryGetPhase(ActionMotionFinder.StrikeTrackPhaseOf(phase), out PoseTrackPhase trackPhase), where);
            PoseTrackSampler.Sample(trackPhase, share, samples);

            PosePartSample hand = samples[(int)PosePart.WeaponHand];
            PosePartSample torso = samples[(int)PosePart.Torso];
            PosePartSample head = samples[(int)PosePart.Head];

            Assert.AreEqual(0f, math.distance(expected.Hand, hand.Point), TOLERANCE, where + " кисть");
            Assert.AreEqual(0f, math.distance(expected.BladeDirection, hand.WeaponDirection), TOLERANCE, where + " клинок");
            Assert.AreEqual(expected.BladeRoll, hand.WeaponRollDegrees, TOLERANCE, where + " крен");
            Assert.AreEqual(expected.Lean, torso.LeanDegrees, TOLERANCE, where + " наклон");
            Assert.AreEqual(expected.Twist, torso.TwistDegrees, TOLERANCE, where + " скрутка");
            Assert.AreEqual(expected.HeadPitch, head.LeanDegrees, TOLERANCE, where + " голова");
            Assert.AreEqual(PoseSpace.Look, head.Space, where + " голова следит за взглядом");

            PosePartSample freeHand = samples[(int)PosePart.FreeHand];

            Assert.AreEqual(motion.UsesOffHand, freeHand.IsPosed, where + " вторая кисть");

            if (motion.UsesOffHand)
                Assert.AreEqual(0f, math.distance(expected.OffHand, freeHand.Point), TOLERANCE, where + " вторая кисть");

            AssertSameFoot(motion, expected, samples, where);
        }

        private static void AssertSameFoot(StrikeMotionData motion, in StrikeSample expected, PosePartSample[] samples, string where)
        {
            PosePartSample left = samples[(int)PosePart.LeftFoot];
            PosePartSample right = samples[(int)PosePart.RightFoot];

            Assert.AreEqual(motion.FootSide == StrikeFootSide.Left, left.IsPosed, where + " левая стопа");
            Assert.AreEqual(motion.FootSide == StrikeFootSide.Right, right.IsPosed, where + " правая стопа");

            if (motion.FootSide == StrikeFootSide.None)
                return;

            PosePartSample foot = motion.FootSide == StrikeFootSide.Left ? left : right;

            Assert.AreEqual(0f, math.distance(expected.Foot, foot.Point), TOLERANCE, where + " стопа");
            Assert.AreEqual(expected.FootPitchDegrees, foot.LeanDegrees, TOLERANCE, where + " носок");
            Assert.IsTrue(foot.HasReachLimit && foot.KeepsWalkerStance, where + " стопа в шаге");
        }
    }
}
