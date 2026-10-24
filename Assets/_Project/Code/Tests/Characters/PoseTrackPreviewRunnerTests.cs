using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Editor.Poses.Plays;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class PoseTrackPreviewRunnerTests
    {
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const float TOLERANCE = 1e-5f;
        private const float PLAYER_FOCUS_HEIGHT = 1f;
        private const float GOBLIN_FOCUS_HEIGHT = 0.7f;
        private const int FIRST_FRAME = 0;

        private Scene _previewScene;
        private CombatCatalog _combat;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _previewScene = EditorSceneManager.NewPreviewScene();
            _combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            Assert.That(_combat, Is.Not.Null);
        }

        [TearDown]
        public void TearDown()
        {
            if (_previewScene.IsValid())
                EditorSceneManager.ClosePreviewScene(_previewScene);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BackwardSeekAndRestartReproduceTheSameBodyTransformsAndFocus(bool goblin)
        {
            PoseTrackPlay play = CreateBowPlay(goblin);
            int frame = play.Phases[0].Ticks * HumanoidPoseStand.FRAMES_PER_TICK / 2;

            using (PoseTrackPreviewRunner runner = CreateRunner(play))
            {
                runner.ShowFrame(frame);
                GameObject firstRoot = _root;
                TransformState[] expected = SnapshotOf(_root);
                Vector3 focus = runner.FocusPoint;
                AssertFocus(runner, goblin);
                Assert.That(_root.scene.handle, Is.EqualTo(_previewScene.handle));

                runner.ShowFrame(frame);
                Assert.That(_root, Is.SameAs(firstRoot), "showing the current frame must not rebuild its stand");
                AssertSnapshot(expected, _root);

                runner.ShowFrame(runner.ShownFrames - 1);
                runner.ShowFrame(frame);
                Assert.That(firstRoot == null, Is.True, "backward seeking must release the previous body");
                AssertSnapshot(expected, _root);
                AssertPosition(runner.FocusPoint, focus);

                GameObject secondRoot = _root;
                runner.Restart();
                Assert.That(secondRoot == null, Is.True);
                Assert.That(_previewScene.GetRootGameObjects(), Is.Empty);
                runner.ShowFrame(frame);

                AssertSnapshot(expected, _root);
                AssertPosition(runner.FocusPoint, focus);
                AssertFocus(runner, goblin);
            }

            Assert.That(_previewScene.GetRootGameObjects(), Is.Empty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DisposeRemovesTheRelocatedBodyAndPreservesItsBorrowedPreviewScene(bool goblin)
        {
            Scene activeScene = SceneManager.GetActiveScene();
            GameObject marker = new GameObject("Unrelated preview object");
            SceneManager.MoveGameObjectToScene(marker, _previewScene);
            GameObject body;
            PoseTrackPreviewRunner runner = CreateRunner(CreateBowPlay(goblin));

            try
            {
                runner.ShowFrame(FIRST_FRAME);
                body = _root;
                Assert.That(_previewScene.GetRootGameObjects().Length, Is.EqualTo(2));
            }
            finally
            {
                runner.Dispose();
            }

            runner.Dispose();

            Assert.That(body == null, Is.True);
            Assert.That(marker != null, Is.True);
            Assert.That(_previewScene.IsValid(), Is.True);
            CollectionAssert.AreEqual(new[] { marker }, _previewScene.GetRootGameObjects());
            Assert.That(SceneManager.GetActiveScene().handle, Is.EqualTo(activeScene.handle));
        }

        [Test]
        public void SwitchingFromPlayerToGoblinAndBackDoesNotCarryThePreviousStandState()
        {
            PlayerBowPlay player = (PlayerBowPlay)CreateBowPlay(false);
            int frame = player.Phases[0].Ticks * HumanoidPoseStand.FRAMES_PER_TICK / 2;
            TransformState[] expected;
            Vector3 expectedFocus;

            using (PoseTrackPreviewRunner runner = CreateRunner(player))
            {
                runner.ShowFrame(frame);
                expected = SnapshotOf(_root);
                expectedFocus = runner.FocusPoint;
            }

            using (PoseTrackPreviewRunner runner = CreateRunner(CreateBowPlay(true)))
            {
                runner.ShowFrame(frame);
                AssertFocus(runner, true);
                Assert.That(_previewScene.GetRootGameObjects().Length, Is.EqualTo(1));
            }

            using (PoseTrackPreviewRunner runner = CreateRunner(player))
            {
                runner.ShowFrame(frame);

                AssertSnapshot(expected, _root);
                AssertPosition(runner.FocusPoint, expectedFocus);
                AssertFocus(runner, false);
                Assert.That(_previewScene.GetRootGameObjects().Length, Is.EqualTo(1));
            }

            Assert.That(_previewScene.GetRootGameObjects(), Is.Empty);
        }

        [Test]
        public void OnlyDedicatedBowPlaysAdvertiseBowSpaceEvenWhenMotionContainsABowAttack()
        {
            PlayerBowPlay bow = (PlayerBowPlay)CreateBowPlay(false);
            CharacterAnimationSettings animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);
            Assert.That(animation, Is.Not.Null);
            PoseMotionPreview preview = new PoseMotionPreview { ShowsAttack = true };
            PlayerMotionPlay swimmingWithBow = new PlayerMotionPlay(
                "Swimming with a bow", CombatContentIds.Weapons.BOW, PosePreviewMotionKind.Swim, animation, preview
            ).WithAttack(bow);
            PoseTrackPlay[] plays =
            {
                bow,
                CreateBowPlay(true),
                new PlayerSeatPlay("Player stagger", CombatContentIds.Weapons.BOW),
                new MobSeatPlay("Goblin stagger", new global::_Project.Code.Editor.Content.AuthoringComposition().Get<global::_Project.Code.Editor.Poses.Stands.MobStandBodies>().Goblin),
                swimmingWithBow
            };
            bool[] expected = { true, true, false, false, false };

            for (int index = 0; index < plays.Length; index++)
            {
                using (PoseTrackPreviewRunner runner = CreateRunner(plays[index]))
                    Assert.That(runner.IsBow, Is.EqualTo(expected[index]), plays[index].Label);
            }

            Assert.That(_previewScene.GetRootGameObjects(), Is.Empty, "metadata must not construct a body");
        }

        private PoseTrackPlay CreateBowPlay(bool goblin)
        {
            PoseTrackPlay play = goblin
                ? (PoseTrackPlay)new GoblinShotPlay("Goblin shot preview test", _combat, CombatContentIds.Actions.Creatures.GOBLIN_BOW_SHOT)
                : new PlayerBowPlay("Player bow preview test", _combat, CombatContentIds.Weapons.BOW);
            Assert.That(play.Phases, Is.Not.Empty);

            return play;
        }

        private PoseTrackPreviewRunner CreateRunner(PoseTrackPlay play)
        {
            return new PoseTrackPreviewRunner(play, root =>
            {
                _root = root;
                SceneManager.MoveGameObjectToScene(root, _previewScene);
            });
        }

        private void AssertFocus(PoseTrackPreviewRunner runner, bool goblin)
        {
            float height = goblin ? GOBLIN_FOCUS_HEIGHT : PLAYER_FOCUS_HEIGHT;

            AssertPosition(runner.FocusPoint, _root.transform.position + Vector3.up * height);
        }

        private TransformState[] SnapshotOf(GameObject root)
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            TransformState[] states = new TransformState[transforms.Length];

            for (int index = 0; index < transforms.Length; index++)
                states[index] = new TransformState(transforms[index]);

            return states;
        }

        private void AssertSnapshot(TransformState[] expected, GameObject root)
        {
            TransformState[] actual = SnapshotOf(root);
            Assert.That(actual.Length, Is.EqualTo(expected.Length));

            for (int index = 0; index < actual.Length; index++)
            {
                Assert.That(actual[index].Name, Is.EqualTo(expected[index].Name));
                AssertPosition(actual[index].Position, expected[index].Position);
                AssertPosition(actual[index].Scale, expected[index].Scale);
                float rotationMatch = Mathf.Abs(Quaternion.Dot(actual[index].Rotation, expected[index].Rotation));
                Assert.That(rotationMatch, Is.EqualTo(1f).Within(TOLERANCE), expected[index].Name);
            }
        }

        private void AssertPosition(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(TOLERANCE));
        }

        private readonly struct TransformState
        {
            public readonly string Name;
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            public readonly Vector3 Scale;

            public TransformState(Transform transform)
            {
                Name = transform.name;
                Position = transform.localPosition;
                Rotation = transform.localRotation;
                Scale = transform.localScale;
            }
        }
    }
}