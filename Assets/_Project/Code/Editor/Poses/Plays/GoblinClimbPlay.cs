using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Plays
{
    /// <summary>Подтягивание гоблина с настоящим ApplyMobClimbSystem: карнизы, которых не умеет путь моба, сюда не добавляются.</summary>
    public sealed class GoblinClimbPlay : MobTrackPlay
    {
        private readonly PoseClimbCourse _course = new PoseClimbCourse(PoseClimbCourseKind.Mantle);

        private PoseClimbRecording _recording;

        public GoblinClimbPlay(string label) : base(label, MobStandBody.Goblin)
        {
            Prepare();
        }

        public override PosePreviewMotionKind MotionKind => PosePreviewMotionKind.Climb;
        public override IWorld PreviewWorld => _course;
        public override PoseClimbRecording ClimbRecording => _recording;
        public override int ShownTicks => _recording.TickCount;

        public override void Prepare()
        {
            _recording = new PoseClimbRecording(_course, true);
            SetPhases(_recording.Phases);
        }

        public override void Write(uint tick, uint startTick, Transform root, ref MobStandFrame frame)
        {
            base.Write(tick, startTick, root, ref frame);
            PoseClimbTick observed = _recording.At(Mathf.Max(0, (int)tick - (int)startTick));
            root.SetPositionAndRotation(observed.Position, observed.Rotation);
            bool isBefore = tick < startTick;
            frame.IsGrounded = isBefore || observed.IsGrounded;
            frame.Climb = isBefore ? default : observed.Climb;
        }

        protected override void WritePhase(in PosePhaseMark phase, uint startTick, ref MobStandFrame frame)
        {
        }
    }
}
