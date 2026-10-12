using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Перенос ударов в дорожки не меняет ни одной точки: дорожка на каждой доле фазы равна прежнему движению.</summary>
    [TestFixture]
    public sealed class StrikeTrackTransferTests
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
