using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Plays
{
    /// <summary>Вход лазания из настоящих тиков, с привычным выбором модели оружия и штатным исполнителем кадра.</summary>
    public sealed class PlayerClimbPlay : PlayerTrackPlay
    {
        private readonly PoseClimbCourse _course;

        private PoseClimbRecording _recording;

        public PlayerClimbPlay(string label, ushort weaponId, PoseClimbCourseKind kind) : base(label, weaponId, default(AbilitySlots))
        {
            _course = new PoseClimbCourse(kind);
            Prepare();
        }

        public override PosePreviewMotionKind MotionKind => PosePreviewMotionKind.Climb;
        public override IWorld PreviewWorld => _course;
        public override PoseClimbRecording ClimbRecording => _recording;
        public override int ShownTicks => _recording.TickCount;

        public override void Prepare()
        {
            _recording = new PoseClimbRecording(_course, false);
            SetPhases(_recording.Phases);
        }

        public override bool TryGetTrackPhase(int index, out PosePhaseMark selected)
        {
            if (_course.Kind != PoseClimbCourseKind.OverhangDown)
                return base.TryGetTrackPhase(index, out selected);

            for (int phase = Phases.Count - 1; phase >= 0; phase--)
            {
                if (Phases[phase].TrackPhaseIndex != index)
                    continue;

                selected = Phases[phase];

                return true;
            }

            selected = default;

            return false;
        }

        public override void Write(uint tick, uint startTick, ref HumanoidPoseInput input)
        {
            base.Write(tick, startTick, ref input);
            int elapsed = (int)tick - (int)startTick;
            input.Shape = _recording.Shape;

            if (elapsed < 0)
            {
                input.RootPosition = new Vector3(0.5f, 0f, 0.5f);

                return;
            }

            PoseClimbTick observed = _recording.At(elapsed);
            input.RootPosition = observed.Position;
            input.RootRotation = observed.Rotation;
            input.IsGrounded = observed.IsGrounded;
            input.Climb = observed.Climb;
        }

        protected override void WritePhase(in PosePhaseMark phase, uint startTick, ref HumanoidPoseInput input)
        {
        }
    }
}
