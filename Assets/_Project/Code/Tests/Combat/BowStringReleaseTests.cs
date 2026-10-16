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
                AssertNear(NockOf(upper), drawn, "Выпуск начинается из сохранённого натяжения.");
                Assert.That(arrow.gameObject.activeInHierarchy, Is.False, "Стрела уже покинула лук на входе выпуска.");

                runner.ShowFrame(releaseFrame + 1);
                Vector3 middle = Vector3.Lerp(drawn, rest, HALF);
                AssertNear(NockOf(upper), middle, "Тетива проходит весь путь независимо от жеста кисти.");
                AssertNear(NockOf(lower), middle, "Обе половины тетивы сходятся в одной точке.");

                runner.ShowFrame(releaseFrame + RELEASE_TICKS * HumanoidPoseStand.FRAMES_PER_TICK);
                AssertNear(NockOf(upper), rest, "После тика тетива полностью вернулась.");
                AssertNear(NockOf(lower), rest, "Нижняя половина полностью вернулась.");

                runner.ShowFrame(recovery.StartTick * HumanoidPoseStand.FRAMES_PER_TICK + 1);
                AssertNear(NockOf(upper), rest, "Возврат кисти больше не растягивает тетиву.");
                AssertNear(NockOf(lower), rest, "Тетива остаётся прямой в recovery.");
            }
        }

        private static Transform Find(GameObject root, string name)
        {
            Transform found = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);
            Assert.That(found, Is.Not.Null, "На настоящей модели нет " + name);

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
