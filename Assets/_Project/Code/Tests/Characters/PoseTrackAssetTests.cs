using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Editor.Poses.Plays;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class PoseTrackAssetTests
    {
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private readonly PoseTrackFactory _poseTrackFactory;
        private readonly PoseTrackValidator _poseTrackValidator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PoseTrackAssetTests()
        {
            _poseTrackFactory = _testComposition.Get<PoseTrackFactory>();
            _poseTrackValidator = _testComposition.Get<PoseTrackValidator>();
        }

        [Test]
        public void AllPoseTracks_HaveNoProblems()
        {
            List<string> problems = new List<string>();
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(PoseTrack));

            Assert.IsNotEmpty(guids, "no tracks");

            foreach (string guid in guids)
            {
                PoseTrack track = AssetDatabase.LoadAssetAtPath<PoseTrack>(AssetDatabase.GUIDToAssetPath(guid));
                _poseTrackValidator.AddProblemsOf(track, problems);
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void EveryPoseTrack_IsPlayedBySomethingInTheGame()
        {
            PoseTrackPlayFinder finder = new PoseTrackPlayFinder();

            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(PoseTrack)))
            {
                PoseTrack track = AssetDatabase.LoadAssetAtPath<PoseTrack>(AssetDatabase.GUIDToAssetPath(guid));
                List<PoseTrackPlay> plays = finder.FindPlaysOf(track);

                Assert.IsNotEmpty(plays, track.name + ": track is never played");

                foreach (PoseTrackPlay play in plays)
                    Assert.Greater(play.ActionTicks, 0, play.Label + ": action has no phases");
            }
        }

        [Test]
        public void StaggerSeat_HasATrackWithTheSeatPhase()
        {
            CharacterAnimationSettings animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);
            PoseTrack seat = animation.Body.StaggerPose.Seat;

            Assert.IsNotNull(seat, "landing has no track");
            Assert.IsTrue(seat.TryGetPhase(CharacterStaggerPoseSettings.SEAT_PHASE, out _));
        }

        [Test]
        public void Validator_FindsAHandNamedBothBySideAndByRole()
        {
            PoseTrack track = _poseTrackFactory.Create(
                new PoseTrackPhase(
                    "Mixed",
                    new PosePartMotion(PosePart.RightHand, new PosePartKey(Vector3.zero)),
                    new PosePartMotion(PosePart.WeaponHand, new PosePartKey(Vector3.zero))
                )
            );

            Assert.AreEqual(1, ProblemsOf(track).Count);
        }

        [Test]
        public void Validator_FindsAPartListedTwice()
        {
            PoseTrack track = _poseTrackFactory.Create(
                new PoseTrackPhase(
                    "Twice",
                    new PosePartMotion(PosePart.Head, new PosePartKey(Vector3.zero)),
                    new PosePartMotion(PosePart.Head, new PosePartKey(Vector3.zero))
                )
            );

            Assert.AreEqual(1, ProblemsOf(track).Count);
        }

        [Test]
        public void Validator_FindsAnAnchorThePartCannotUse()
        {
            PoseTrack track = _poseTrackFactory.Create(
                new PoseTrackPhase(
                    "Wrong anchors",
                    new PosePartMotion(PosePart.LeftHand, new PosePartKey(Vector3.zero)).WithSpace(PoseSpace.StanceFoot),
                    new PosePartMotion(PosePart.Torso, new PosePartKey(Vector3.zero)).WithSpace(PoseSpace.Ground)
                )
            );

            Assert.AreEqual(2, ProblemsOf(track).Count);
        }

        private List<string> ProblemsOf(PoseTrack track)
        {
            List<string> problems = new List<string>();

            try
            {
                _testComposition.Get<PoseTrackValidator>().AddProblemsOf(track, problems);
            }
            finally
            {
                Object.DestroyImmediate(track);
            }

            return problems;
        }
    }
}
