using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Plays
{
    /// <summary>Плавание гоблина тем же циклическим исполнителем, включая ноги во время выстрела.</summary>
    public sealed class GoblinSwimPlay : MobTrackPlay
    {
        private const int MOTION_TICKS = 120;
        private const int ATTACK_START_TICK = 30;
        private const float TICK_SECONDS = MobPoseStand.FRAMES_PER_TICK * MobPoseStand.FRAME_SECONDS;

        private readonly PoseMotionPreview _preview;
        private readonly CharacterAnimationSettings _animation;
        private readonly GoblinShotPlay _shot;

        public GoblinSwimPlay(string label, CombatCatalog combat, CharacterAnimationSettings animation, PoseMotionPreview preview) : base(label, MobStandBody.Goblin)
        {
            _preview = preview;
            _animation = animation;
            _shot = new GoblinShotPlay("Swimming shot", combat, GoblinShotPlay.SHOT_ID);
            AddPhase(CombatActionPhase.Neutral, MOTION_TICKS);
        }

        public override PosePreviewMotionKind MotionKind => PosePreviewMotionKind.Swim;

        public override PoseMotionPreview PreviewMotion => _preview;

        public override float FullSwimSpeed => _animation.Body.SwimPose.FullStrokeSpeed;

        public override bool IsPlayingTrackPhase(int index, CombatActionPhase phase)
        {
            return phase == CombatActionPhase.Neutral && (index == 0 || index == 1);
        }

        public override string PhaseNameOf(CombatActionPhase phase)
        {
            return "Swimming";
        }

        public override void Write(uint tick, uint startTick, Transform root, ref MobStandFrame frame)
        {
            base.Write(tick, startTick, root, ref frame);
            bool isSwimming = frame.IsSwimming;
            bool hasShot = isSwimming && _preview.ShowsAttack;

            if (hasShot)
                _shot.Write(tick, startTick + ATTACK_START_TICK, root, ref frame);

            int elapsedTicks = Mathf.Clamp((int)tick - (int)startTick, 0, MOTION_TICKS);
            root.position = new Vector3(0f, 0f, elapsedTicks * TICK_SECONDS * _preview.SwimSpeed);
            frame.IsGrounded = isSwimming == false;
            frame.IsSwimming = isSwimming;
        }

        protected override void WritePhase(in PosePhaseMark phase, uint startTick, ref MobStandFrame frame)
        {
            frame.IsSwimming = true;
        }
    }
}
