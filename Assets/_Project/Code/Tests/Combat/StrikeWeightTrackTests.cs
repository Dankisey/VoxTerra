using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Вес в дорожках ударов: боковой замах ведёт таз, а стопа, поднятая ради веса, не спорит с ходьбой.</summary>
    [TestFixture]
    public sealed class StrikeWeightTrackTests
    {
        private const string TRACKS_FOLDER = "Assets/_Project/Settings/Combat/Animations/Tracks";

        /// <summary>С такого поворота плеч за фазу замах читается боковым.</summary>
        private const float SIDE_SWING_DEGREES = 40f;

        /// <summary>Сколько поворота плеч должен взять таз: меньше — тело стоит, пока ездят плечи.</summary>
        private const float MIN_HIPS_SHARE = 0.3f;

        private static readonly string[] SWING_PHASES = { "Windup", "Active" };
        private static readonly string[] WALKING_YIELD_TRACKS = { "TrollOverheadStrike", "TrollSweep" };
        private static readonly string[] PLANTED_FOOT_TRACKS = { "TrollBellyFlop", "Kick" };

        [Test]
        public void SideSwings_TurnTheHips_WithTheShoulders()
        {
            List<string> failures = new List<string>();
            int sideSwings = 0;

            foreach (PoseTrack track in LoadTracks())
            {
                for (int index = 0; index < track.PhaseCount; index++)
                {
                    track.TryGetPhase(index, out PoseTrackPhase phase);

                    if (System.Array.IndexOf(SWING_PHASES, phase.Name) < 0)
                        continue;

                    float hipsTurn = TwistChangeOf(phase, PosePart.Hips);
                    float shouldersTurn = hipsTurn + TwistChangeOf(phase, PosePart.Torso);

                    if (Mathf.Abs(shouldersTurn) < SIDE_SWING_DEGREES)
                        continue;

                    sideSwings++;
                    bool turnsTheSameWay = hipsTurn * shouldersTurn > 0f;
                    bool takesEnough = Mathf.Abs(hipsTurn) >= Mathf.Abs(shouldersTurn) * MIN_HIPS_SHARE;

                    if (turnsTheSameWay == false || takesEnough == false)
                        failures.Add($"{track.name}.{phase.Name}: shoulders {shouldersTurn:F0}°, hips {hipsTurn:F0}°");
                }
            }

            Assert.That(sideSwings, Is.GreaterThan(0), "No side swing found: the check would pass on nothing.");
            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        [Test]
        public void TrollWeightFeet_YieldToWalking_AndKicksAndTheFlopKeepTheirFeet()
        {
            foreach (string name in WALKING_YIELD_TRACKS)
            {
                List<PosePartMotion> feet = FeetOf(LoadTrack(name));

                Assert.That(feet, Is.Not.Empty, name);
                Assert.That(feet.TrueForAll(foot => foot.YieldsToWalking), Is.True, $"{name}: every foot it lifts for weight yields to walking.");
            }

            foreach (string name in PLANTED_FOOT_TRACKS)
            {
                List<PosePartMotion> feet = FeetOf(LoadTrack(name));

                Assert.That(feet.TrueForAll(foot => foot.YieldsToWalking == false), Is.True, $"{name}: its feet have to land wherever the body goes.");
            }
        }

        private static float TwistChangeOf(PoseTrackPhase phase, PosePart part)
        {
            foreach (PosePartMotion motion in phase.Parts)
            {
                if (motion.Part == part)
                    return motion.To.TwistDegrees - motion.From.TwistDegrees;
            }

            return 0f;
        }

        private static List<PosePartMotion> FeetOf(PoseTrack track)
        {
            List<PosePartMotion> feet = new List<PosePartMotion>();

            for (int index = 0; index < track.PhaseCount; index++)
            {
                track.TryGetPhase(index, out PoseTrackPhase phase);

                foreach (PosePartMotion motion in phase.Parts)
                {
                    bool isFoot = motion.Part == PosePart.LeftFoot || motion.Part == PosePart.RightFoot;

                    if (isFoot)
                        feet.Add(motion);
                }
            }

            return feet;
        }

        private static IEnumerable<PoseTrack> LoadTracks()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:PoseTrack", new[] { TRACKS_FOLDER }))
                yield return AssetDatabase.LoadAssetAtPath<PoseTrack>(AssetDatabase.GUIDToAssetPath(guid));
        }

        private static PoseTrack LoadTrack(string name)
        {
            PoseTrack track = AssetDatabase.LoadAssetAtPath<PoseTrack>($"{TRACKS_FOLDER}/{name}.asset");
            Assert.That(track, Is.Not.Null, name);

            return track;
        }
    }
}
