using System.Collections.Generic;
using System.IO;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Plays;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Tests.Infrastructure;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class PoseTrackPreviewTests
    {
        private const float TOLERANCE = 1e-5f;
        private const uint START_TICK = 100u;
        private const string SAVE_TEST_PATH = "Assets/_Project/Code/Tests/Characters/PoseTrackSaveTest.asset";
        private readonly PoseTrackFactory _poseTrackFactory;
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PoseTrackPreviewTests()
        {
            _poseTrackFactory = _testComposition.Get<PoseTrackFactory>();
        }

        [Test]
        public void BodyAbility_PreviewsEveryEquippedWeaponAndUnarmedWithTheSameActionTiming()
        {
            CombatCatalog combat = _contentFinder.LoadGameplayAssets().CombatCatalog;
            StrikeAnimation animation = FindStrikeAnimation(CombatContentIds.Actions.Abilities.KICK);
            List<PoseTrackPlay> plays = new PoseTrackPlayFinder().FindPlaysOf(animation.Track);
            List<ushort> weapons = new List<ushort>();
            int actionTicks = 0;

            foreach (PoseTrackPlay play in plays)
            {
                if (play is not PlayerStrikePlay player)
                    continue;

                weapons.Add(player.WeaponId);
                HumanoidPoseInput input = default(HumanoidPoseInput);
                player.Write(START_TICK, START_TICK, ref input);
                Assert.AreEqual(player.WeaponId, input.Action.EquippedWeaponId);
                Assert.AreEqual((ushort)CombatActionId.Ability, input.Action.VisibleAction.ActionId);
                Assert.IsFalse(play.HasWeaponPose, "kick remains a body action with any weapon");

                if (actionTicks == 0)
                    actionTicks = player.ActionTicks;

                Assert.AreEqual(actionTicks, player.ActionTicks);
            }

            List<ushort> expected = new List<ushort> { 0 };

            foreach (WeaponDefinition weapon in combat.Definitions.Weapons)
                expected.Add(weapon.Id);

            CollectionAssert.AreEquivalent(expected, weapons);
        }

        [Test]
        public void ArmedAbility_PreviewsOnlyCompatibleMeleeWeapons()
        {
            CombatCatalog combat = _contentFinder.LoadGameplayAssets().CombatCatalog;
            StrikeAnimation animation = FindStrikeAnimation(CombatContentIds.Actions.Abilities.PARRY);
            List<PoseTrackPlay> plays = new PoseTrackPlayFinder().FindPlaysOf(animation.Track);
            List<ushort> weapons = new List<ushort>();

            foreach (PoseTrackPlay play in plays)
            {
                if (play is not PlayerStrikePlay player)
                    continue;

                weapons.Add(player.WeaponId);
                Assert.IsTrue(play.HasWeaponPose);
                Assert.IsInstanceOf<MeleeWeaponDefinition>(combat.Definitions.WeaponById(player.WeaponId));
            }

            Assert.IsNotEmpty(weapons);
            CollectionAssert.DoesNotContain(weapons, (ushort)0);
        }

        [Test]
        public void EditingAKey_ChangesTheOriginalTrackAndUndoRestoresItWithoutChangingTheOtherKey()
        {
            Vector3 from = new Vector3(0.1f, 0.7f, 0.2f);
            Vector3 to = new Vector3(0.3f, 0.8f, 0.4f);
            PoseTrack track = _poseTrackFactory.Create(new PoseTrackPhase("Move", new PosePartMotion(PosePart.RightHand, new PosePartKey(from), new PosePartKey(to))));

            try
            {
                Undo.IncrementCurrentGroup();

                using (PoseTrackEdit edit = new PoseTrackEdit(track))
                {
                    edit.SetVector(0, 0, PosePartMotion.FROM_FIELD, PosePartKey.POINT_FIELD, Vector3.one);
                    track.TryGetPhase(0, out PoseTrackPhase phase);
                    Assert.AreEqual(Vector3.one, phase.Parts[0].From.Point);
                    Assert.AreEqual(to, phase.Parts[0].To.Point);
                    Undo.FlushUndoRecordObjects();
                    Undo.PerformUndo();
                    track.TryGetPhase(0, out phase);
                    Assert.AreEqual(from, phase.Parts[0].From.Point);
                    Assert.AreEqual(to, phase.Parts[0].To.Point);
                    Undo.PerformRedo();
                    track.TryGetPhase(0, out phase);
                    Assert.AreEqual(Vector3.one, phase.Parts[0].From.Point);
                }
            }
            finally
            {
                Undo.ClearUndo(track);
                Object.DestroyImmediate(track);
            }
        }

        [Test]
        public void RevertSaved_RestoresTheLatestSaveAndUndoKeepsUnsavedEditsWithoutWritingTheFile()
        {
            PoseTrack track = _poseTrackFactory.Create(
                new PoseTrackPhase("Move", new PosePartMotion(PosePart.WeaponHand, new PosePartKey(Vector3.zero), new PosePartKey(Vector3.one))));
            string path = AssetDatabase.GenerateUniqueAssetPath(SAVE_TEST_PATH);
            AssetDatabase.CreateAsset(track, path);

            try
            {
                using (PoseTrackEdit edit = new PoseTrackEdit(track))
                {
                    edit.SetVector(0, 0, PosePartMotion.FROM_FIELD, PosePartKey.POINT_FIELD, Vector3.up);
                    AssetDatabase.SaveAssetIfDirty(track);
                    string saved = EditorJsonUtility.ToJson(track);
                    string file = File.ReadAllText(path);
                    edit.SetVector(0, 0, PosePartMotion.FROM_FIELD, PosePartKey.POINT_FIELD, Vector3.right);
                    edit.SetVector(0, 0, PosePartMotion.TO_FIELD, PosePartKey.WEAPON_DIRECTION_FIELD, Vector3.back);
                    edit.SetVector(0, 0, string.Empty, PosePartMotion.ARC_FIELD, Vector3.forward);
                    edit.Update();
                    edit.PhaseAt(0).FindPropertyRelative(PoseTrackPhase.EASE_FIELD).floatValue = 2f;
                    edit.Apply();
                    Undo.FlushUndoRecordObjects();
                    string unsaved = EditorJsonUtility.ToJson(track);
                    Undo.IncrementCurrentGroup();

                    Assert.IsTrue(edit.CanRestoreSaved);
                    Assert.IsTrue(edit.TryRestoreSaved());
                    Assert.AreEqual(saved, EditorJsonUtility.ToJson(track), "entire track comes from latest Save, not window opening");
                    Assert.AreEqual(file, File.ReadAllText(path), "reset does not write to disk");
                    Undo.PerformUndo();
                    Assert.AreEqual(unsaved, EditorJsonUtility.ToJson(track));
                    Undo.PerformRedo();
                    Assert.AreEqual(saved, EditorJsonUtility.ToJson(track));
                }
            }
            finally
            {
                Undo.ClearUndo(track);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [TestCase(PoseSpace.Body, 1f)]
        [TestCase(PoseSpace.Ground, 1f)]
        [TestCase(PoseSpace.StanceFoot, 1f)]
        [TestCase(PoseSpace.Aim, 1f)]
        [TestCase(PoseSpace.Body, 0.72f)]
        [TestCase(PoseSpace.Ground, 0.72f)]
        [TestCase(PoseSpace.StanceFoot, 0.72f)]
        [TestCase(PoseSpace.Aim, 0.72f)]
        public void HandleCoordinates_RespectTheGameSpaceAndScaleExactlyOnce(PoseSpace space, float scale)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();

            try
            {
                GameObject root = new GameObject("Pose handle space test");
                SceneManager.MoveGameObjectToScene(root, scene);
                CreatureRigView rig = _testComposition.AddComponent<CreatureRigView>(root);
                Quaternion bodyTurn = Quaternion.Euler(0f, 37f, 0f);
                root.transform.SetPositionAndRotation(new Vector3(0.3f, 0f, 0.2f), bodyTurn);
                root.transform.localScale = Vector3.one * 1.3f;
                CharacterProportions body = new CharacterProportions(scale, 0.08f * scale, 0.5f * scale, 1.2f * scale, 0.2f * scale, scale, scale, 0f, 0f, 0.1f * scale, 0f, 0f);
                PoseFrame frame = new PoseFrame(default, rig, body, 0f, 0f, 0f, new PoseStandGround(), null,
                    movementStepDependency: _testComposition.Get<MovementStep>()
                );
                Quaternion aimTurn = Quaternion.Euler(20f, 70f, -5f);
                PoseTrackPreviewSpace axes = new PoseTrackPreviewSpace(space, PosePart.LeftFoot, frame, new PoseTrackAim(aimTurn, 0f));
                Vector3 authored = new Vector3(0.2f, 0.3f, 0.4f);
                Vector3 expected = root.transform.position + bodyTurn * (authored * scale);

                if (space == PoseSpace.Ground)
                    expected.y = authored.y * scale;

                if (space == PoseSpace.StanceFoot)
                    expected += bodyTurn * new Vector3(-body.StanceHalfWidth, body.AnkleHeight, 0f);

                if (space == PoseSpace.Aim)
                {
                    Vector3 shoulder = root.transform.position + bodyTurn * new Vector3(0f, body.ShoulderHeight, 0f);
                    expected = shoulder + aimTurn * Quaternion.Inverse(bodyTurn) * (expected - shoulder);
                }

                Vector3 world = axes.WorldPoint(authored);
                Assert.Less(Vector3.Distance(expected, world), TOLERANCE);
                Assert.Less(Vector3.Distance(authored, axes.AuthoredPoint(world)), TOLERANCE);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private StrikeAnimation FindStrikeAnimation(ushort actionId)
        {
            CombatActionDefinition action = _contentFinder.FindAction(actionId);
            ActionPresentationCatalog presentations = _contentFinder.LoadGameplayAssets().ActionPresentationCatalog;
            bool hasAnimation = presentations.TryGetPose(action, out StrikeAnimation animation);
            Assert.That(hasAnimation, Is.True, "ActionPresentationCatalog has no strike animation for action " + actionId);

            return animation;
        }
    }
}
