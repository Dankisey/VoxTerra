using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Editor.Poses.Plays;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class PoseTrackAssetTests
    {
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";

        [Test]
        public void AllPoseTracks_HaveNoProblems()
        {
            List<string> problems = new List<string>();
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(PoseTrack));

            Assert.IsNotEmpty(guids, "дорожек нет");

            foreach (string guid in guids)
            {
                PoseTrack track = AssetDatabase.LoadAssetAtPath<PoseTrack>(AssetDatabase.GUIDToAssetPath(guid));
                PoseTrackValidator.AddProblemsOf(track, problems);
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <remarks>Дорожку, которую никто не играет, окно предпросмотра не покажет, а игра не увидит.</remarks>
        [Test]
        public void EveryPoseTrack_IsPlayedBySomethingInTheGame()
        {
            PoseTrackPlayFinder finder = new PoseTrackPlayFinder();

            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(PoseTrack)))
            {
                PoseTrack track = AssetDatabase.LoadAssetAtPath<PoseTrack>(AssetDatabase.GUIDToAssetPath(guid));
                List<PoseTrackPlay> plays = finder.FindPlaysOf(track);

                Assert.IsNotEmpty(plays, track.name + ": дорожку никто не играет");

                foreach (PoseTrackPlay play in plays)
                    Assert.Greater(play.ActionTicks, 0, play.Label + ": у действия нет фаз");
            }
        }

        [Test]
        public void StaggerSeat_HasATrackWithTheSeatPhase()
        {
            CharacterAnimationSettings animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);
            PoseTrack seat = animation.Body.StaggerPose.Seat;

            Assert.IsNotNull(seat, "посадке не назначена дорожка");
            Assert.IsTrue(seat.TryGetPhase(CharacterStaggerPoseSettings.SEAT_PHASE, out _));
        }

        [Test]
        public void Validator_FindsAHandNamedBothBySideAndByRole()
        {
            PoseTrack track = PoseTrack.Create(
                PoseTrackPhase.Create(
                    "Mixed",
                    PosePartMotion.Still(PosePart.RightHand, PosePartKey.At(Vector3.zero)),
                    PosePartMotion.Still(PosePart.WeaponHand, PosePartKey.At(Vector3.zero))
                )
            );

            Assert.AreEqual(1, ProblemsOf(track).Count);
        }

        [Test]
        public void Validator_FindsAPartListedTwice()
        {
            PoseTrack track = PoseTrack.Create(
                PoseTrackPhase.Create(
                    "Twice",
                    PosePartMotion.Still(PosePart.Head, PosePartKey.At(Vector3.zero)),
                    PosePartMotion.Still(PosePart.Head, PosePartKey.At(Vector3.zero))
                )
            );

            Assert.AreEqual(1, ProblemsOf(track).Count);
        }

        [Test]
        public void Validator_FindsAnAnchorThePartCannotUse()
        {
            PoseTrack track = PoseTrack.Create(
                PoseTrackPhase.Create(
                    "Wrong anchors",
                    PosePartMotion.Still(PosePart.LeftHand, PosePartKey.At(Vector3.zero)).WithSpace(PoseSpace.StanceFoot),
                    PosePartMotion.Still(PosePart.Torso, PosePartKey.At(Vector3.zero)).WithSpace(PoseSpace.Ground)
                )
            );

            Assert.AreEqual(2, ProblemsOf(track).Count);
        }

        private static List<string> ProblemsOf(PoseTrack track)
        {
            List<string> problems = new List<string>();

            try
            {
                PoseTrackValidator.AddProblemsOf(track, problems);
            }
            finally
            {
                Object.DestroyImmediate(track);
            }

            return problems;
        }
    }
}
