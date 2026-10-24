using System.Linq;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Plays;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class BowStringReleaseTests
    {
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const ushort GOBLIN_SHOT_ID = 302;
        private const float POSITION_TOLERANCE = 1e-4f;
        private const float MIN_DRAW_DISTANCE = 0.1f;
        private const float HALF = 0.5f;
        private const int RELEASE_TICKS = 1;

        [TestCase(false)]
        [TestCase(true)]
        public void Shot_ReturnsTheWholeStringInOneTick_WithoutFollowingTheRecoveryHand(bool isGoblin)
        {
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            PoseTrackPlay play = isGoblin
                ? new GoblinShotPlay("Goblin shot", combat, GOBLIN_SHOT_ID)
                : new PlayerBowPlay("Player shot", combat, (ushort)CombatActionId.Bow);
            GameObject root = null;

            using (PoseTrackPreviewRunner runner = new PoseTrackPreviewRunner(play, body => root = body))
            {
                runner.ShowFrame(0);
                Transform upper = Find(root, "Upper String");
                Transform lower = Find(root, "Lower String");
                Transform arrow = Find(root, "Nock");
                Vector3 rest = (AnchorOf(upper) + AnchorOf(lower)) * HALF;
                CombatActionPhase releasePhase = isGoblin ? CombatActionPhase.Active : CombatActionPhase.Release;
                PosePhaseMark release = play.Phases.First(phase => phase.Phase == releasePhase);
                PosePhaseMark recovery = play.Phases.First(phase => phase.Phase == CombatActionPhase.Recovery);
                int releaseFrame = release.StartTick * HumanoidPoseStand.FRAMES_PER_TICK;

                runner.ShowFrame(releaseFrame - 1);
                Vector3 drawn = NockOf(upper);
                Assert.That(Vector3.Distance(drawn, rest), Is.GreaterThan(MIN_DRAW_DISTANCE));
                Assert.That(arrow.gameObject.activeInHierarchy, Is.True);

                runner.ShowFrame(releaseFrame);
                AssertNear(NockOf(upper), drawn, "Release starts from the saved draw.");
                Assert.That(arrow.gameObject.activeInHierarchy, Is.False, "Arrow has already left the bow at release start.");

                runner.ShowFrame(releaseFrame + 1);
                Vector3 middle = Vector3.Lerp(drawn, rest, HALF);
                AssertNear(NockOf(upper), middle, "String travels the full distance regardless of hand motion.");
                AssertNear(NockOf(lower), middle, "Both string halves meet at one point.");

                runner.ShowFrame(releaseFrame + RELEASE_TICKS * HumanoidPoseStand.FRAMES_PER_TICK);
                AssertNear(NockOf(upper), rest, "String has fully returned after one tick.");
                AssertNear(NockOf(lower), rest, "Lower half has fully returned.");

                runner.ShowFrame(recovery.StartTick * HumanoidPoseStand.FRAMES_PER_TICK + 1);
                AssertNear(NockOf(upper), rest, "Returning hand no longer stretches the string.");
                AssertNear(NockOf(lower), rest, "String stays straight in recovery.");
            }
        }

        private static Transform Find(GameObject root, string name)
        {
            Transform found = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);
            Assert.That(found, Is.Not.Null, "Actual model lacks " + name);

            return found;
        }

        private static Vector3 NockOf(Transform segment)
        {
            return segment.localPosition + segment.localRotation * Vector3.up * segment.localScale.y * HALF;
        }

        private static Vector3 AnchorOf(Transform segment)
        {
            return segment.localPosition - segment.localRotation * Vector3.up * segment.localScale.y * HALF;
        }

        private static void AssertNear(Vector3 actual, Vector3 expected, string message)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(POSITION_TOLERANCE), message);
        }
    }
}
