using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Plays
{
    public sealed class PlayerMotionPlay : PlayerTrackPlay
    {
        private const int MOTION_TICKS = 120;
        private const int ATTACK_START_TICK = 30;
        private const float TICK_SECONDS = HumanoidPoseStand.FRAMES_PER_TICK * HumanoidPoseStand.FRAME_SECONDS;

        private readonly PosePreviewMotionKind _kind;
        private readonly PoseMotionPreview _preview;
        private readonly CharacterAnimationSettings _animation;

        private PlayerTrackPlay _attack;

        public PlayerMotionPlay(string label, ushort weaponId, PosePreviewMotionKind kind, CharacterAnimationSettings animation, PoseMotionPreview preview)
            : base(label, weaponId, default(AbilitySlots))
        {
            _kind = kind;
            _animation = animation;
            _preview = preview;
            AddPhase(CombatActionPhase.Neutral, MOTION_TICKS);
        }

        public override PosePreviewMotionKind MotionKind => _kind;

        public override PoseMotionPreview PreviewMotion => _preview;

        public override float FullSwimSpeed => _animation.Body.SwimPose.FullStrokeSpeed;

        public PlayerMotionPlay WithAttack(PlayerTrackPlay attack)
        {
            _attack = attack;

            return this;
        }

        public override bool IsPlayingTrackPhase(int index, CombatActionPhase phase)
        {
            return phase == CombatActionPhase.Neutral && (index == 0 || (_kind == PosePreviewMotionKind.Swim && index == 1));
        }

        public override string PhaseNameOf(CombatActionPhase phase)
        {
            return _kind switch
            {
                PosePreviewMotionKind.Swim => "Swimming",
                PosePreviewMotionKind.Fall => "Falling",
                _ => "Gliding"
            };
        }

        public override void Write(uint tick, uint startTick, ref HumanoidPoseInput input)
        {
            base.Write(tick, startTick, ref input);
            bool isMoving = input.IsSwimming || input.Glide.IsOpen;
            bool hasAttack = isMoving && _kind == PosePreviewMotionKind.Swim && _preview.ShowsAttack && _attack != null;

            if (hasAttack)
                _attack.Write(tick, startTick + ATTACK_START_TICK, ref input);

            int elapsedTicks = Mathf.Clamp((int)tick - (int)startTick, 0, MOTION_TICKS);
            float seconds = elapsedTicks * TICK_SECONDS;
            bool isFalling = _kind == PosePreviewMotionKind.Fall;
            input.IsGrounded = isMoving == false && isFalling == false;
            input.IsSwimming = isMoving && _kind == PosePreviewMotionKind.Swim;
            input.RootPosition = _kind == PosePreviewMotionKind.Swim ? new float3(0f, 0f, seconds * _preview.SwimSpeed) : float3.zero;
            input.Glide = new GlideState
            {
                IsOpen = isMoving && _kind == PosePreviewMotionKind.Glide,
                Pitch = math.radians(_preview.PitchDegrees),
                Bank = math.radians(_preview.BankDegrees)
            };
        }

        protected override void WritePhase(in PosePhaseMark phase, uint startTick, ref HumanoidPoseInput input)
        {
            input.IsSwimming = _kind == PosePreviewMotionKind.Swim;
            input.Glide = new GlideState { IsOpen = _kind == PosePreviewMotionKind.Glide };
            input.IsGrounded = _kind != PosePreviewMotionKind.Fall;
        }
    }
}
