using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Plays;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using _Project.Code.Editor.Content;
using _Project.Code.Tests.Infrastructure;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class PoseClimbPreviewTests
    {
        private const float TOLERANCE = 1e-5f;
        private readonly PoseTrackSampler _poseTrackSampler;
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PoseClimbPreviewTests()
        {
            _poseTrackSampler = _testComposition.Get<PoseTrackSampler>();
        }

        [TestCase(PoseClimbCourseKind.Mantle, ClimbMode.Mantling, false)]
        [TestCase(PoseClimbCourseKind.OverhangUp, ClimbMode.PassingOverhang, false)]
        [TestCase(PoseClimbCourseKind.OverhangDown, ClimbMode.PassingOverhang, true)]
        [TestCase(PoseClimbCourseKind.Slip, ClimbMode.Slipping, false)]
        public void PlayerCourses_ReachTheRequestedTransitionUsingActualSimulation(PoseClimbCourseKind kind, ClimbMode mode, bool goesDown)
        {
            PoseClimbCourse course = new PoseClimbCourse(kind);
            PoseClimbRecording recording = new PoseClimbRecording(course, false);
            bool reached = false;
            float firstProgress = 0f;
            float lastProgress = 0f;

            for (int tick = 0; tick < recording.TickCount; tick++)
            {
                PoseClimbTick frame = recording.At(tick);
                bool isWanted = frame.Climb.Mode == mode && (mode != ClimbMode.PassingOverhang || (frame.Climb.TransitionTo.y < frame.Climb.TransitionFrom.y) == goesDown);

                if (isWanted)
                {
                    if (reached == false)
                        firstProgress = frame.Climb.TransitionProgress;

                    reached = true;
                    lastProgress = frame.Climb.TransitionProgress;
                }

                bool isBlocked = default(VoxelBox).IsBlocked(course, frame.Position, recording.Shape.Radius, recording.Shape.Height, out _, out _);
                Assert.IsFalse(isBlocked, "actual simulation must keep the preview body outside the course");
            }

            Assert.IsTrue(reached, "course must reach its advertised transition, not merely render an injected ClimbMode");
            Assert.Greater(lastProgress, firstProgress);
        }

        [Test]
        public void GoblinCourse_ReachesMantleThroughTheMobSystemWithoutInventingOverhangs()
        {
            PoseClimbRecording recording = new PoseClimbRecording(new PoseClimbCourse(PoseClimbCourseKind.Mantle), true);
            bool sawMantle = false;
            bool reachedTop = false;

            for (int tick = 0; tick < recording.TickCount; tick++)
            {
                PoseClimbTick frame = recording.At(tick);
                sawMantle |= frame.Climb.Mode == ClimbMode.Mantling;
                reachedTop |= frame.Position.y >= PoseClimbCourse.LEDGE_HEIGHT && frame.Climb.Mode == ClimbMode.None;
                Assert.AreNotEqual(ClimbMode.PassingOverhang, frame.Climb.Mode);
                Assert.AreNotEqual(ClimbMode.Slipping, frame.Climb.Mode);
            }

            Assert.IsTrue(sawMantle);
            Assert.IsTrue(reachedTop);
        }

        [Test]
        public void RecordingAndPrepare_LeaveTheGameSettingsUntouchedAndReplayTheSameNativeTicks()
        {
            MovementSettings settings = _contentFinder.LoadGameplayAssets().MovementSettings;
            string movementBefore = EditorJsonUtility.ToJson(settings);
            string climbBefore = EditorJsonUtility.ToJson(settings.Climb);
            PlayerClimbPlay play = new PlayerClimbPlay("Climb reset test", 0, PoseClimbCourseKind.OverhangDown);
            PoseClimbRecording first = play.ClimbRecording;
            play.Prepare();
            PoseClimbRecording second = play.ClimbRecording;
            Assert.AreEqual(first.TickCount, second.TickCount);

            for (int tick = 0; tick < first.TickCount; tick++)
            {
                Assert.AreEqual(first.At(tick).Position, second.At(tick).Position);
                Assert.AreEqual(first.At(tick).Climb.Mode, second.At(tick).Climb.Mode);
                Assert.AreEqual(first.At(tick).Climb.TransitionProgress, second.At(tick).Climb.TransitionProgress);
            }

            Assert.AreEqual(movementBefore, EditorJsonUtility.ToJson(settings));
            Assert.AreEqual(climbBefore, EditorJsonUtility.ToJson(settings.Climb));
        }

        [Test]
        public void PreviewRestart_ReplaysTheSameOwnerClocksAndUsesRecordedTimesForTheCurve()
        {
            PlayerClimbPlay play = new PlayerClimbPlay("Mantle preview test", 0, PoseClimbCourseKind.Mantle);
            Assert.IsTrue(play.TryGetTrackPhase(1, out PosePhaseMark phase));
            int frame = (phase.StartTick + phase.Ticks / 2) * HumanoidPoseStand.FRAMES_PER_TICK;
            Scene scene = EditorSceneManager.NewPreviewScene();

            try
            {
                using (PoseTrackPreviewRunner runner = new PoseTrackPreviewRunner(play, root => SceneManager.MoveGameObjectToScene(root, scene)))
                {
                    runner.ShowFrame(frame);
                    PoseTrackPreviewTime before = runner.ShownTime;
                    Assert.NotNull(before.Phase);
                    PoseTrackPreviewCycle curve = runner.Cycle;
                    Assert.IsTrue(curve.HasTimeline);
                    PoseTrackPreviewTime start = curve.TimeAt(0f);
                    PoseTrackPreviewTime end = curve.TimeAt(1f);
                    Assert.Greater(end.Clocks.Main, start.Clocks.Main);
                    Assert.Greater(end.Clocks.Secondary, start.Clocks.Secondary);
                    PoseTrackCycleCurve sampler = new PoseTrackCycleCurve();
                    PosePartSample[] expected = new PosePartSample[_poseTrackSampler.PartCount];
                    _poseTrackSampler.Sample(end.Phase, end.PhaseShare, end.Clocks, expected);
                    PosePartSample actual = sampler.SampleAt(PosePart.LeftFoot, end.Phase, curve, 1f);
                    Assert.Less(Vector3.Distance(expected[(int)PosePart.LeftFoot].Point, actual.Point), TOLERANCE);
                    runner.ShowFrame(runner.ShownFrames - 1);
                    runner.ShowFrame(frame);
                    PoseTrackPreviewTime after = runner.ShownTime;
                    Assert.AreEqual(before.Clocks.Main, after.Clocks.Main);
                    Assert.AreEqual(before.Clocks.Secondary, after.Clocks.Secondary);
                    Assert.AreEqual(before.PhaseShare, after.PhaseShare);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
