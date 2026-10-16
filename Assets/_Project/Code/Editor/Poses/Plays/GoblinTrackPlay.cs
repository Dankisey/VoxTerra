using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Plays
{
    /// <summary>Дорожку играет гоблин: он стоит на земле и смотрит вперёд, а его действие идёт по своим фазам.</summary>
    public abstract class GoblinTrackPlay : PoseTrackPlay
    {
        /// <summary>Как далеко впереди точка, в которую смотрит гоблин без цели, м.</summary>
        private const float FAR_AIM = 16f;

        private const float AIM_HEIGHT = 1f;
        private const float PREVIEW_FOCUS_HEIGHT = 0.7f;

        protected GoblinTrackPlay(string label) : base(label)
        {
        }

        public override float PreviewFocusHeight => PREVIEW_FOCUS_HEIGHT;

        public override IPosePreviewStand CreatePreviewStand(IWorld world)
        {
            return new GoblinPosePreviewStand(this, world);
        }

        /// <param name="root">Корень тела гоблина: от него считается точка взгляда.</param>
        /// <param name="startTick">Тик, с которого идёт действие.</param>
        public virtual void Write(uint tick, uint startTick, Transform root, ref GoblinPoseFrame frame)
        {
            float3 ahead = (float3)root.position + new float3(0f, AIM_HEIGHT, 0f) + (float3)root.forward * FAR_AIM;
            frame = default(GoblinPoseFrame);
            frame.IsGrounded = true;
            frame.AimPoint = ahead;
            frame.LookPoint = ahead;

            int actionTick = (int)tick - (int)startTick;

            if (TryGetPhaseAt(actionTick, out PosePhaseMark phase))
                WritePhase(phase, startTick, ref frame);
        }

        protected abstract void WritePhase(in PosePhaseMark phase, uint startTick, ref GoblinPoseFrame frame);
    }
}
