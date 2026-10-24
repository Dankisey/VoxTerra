using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Plays
{
    public abstract class MobTrackPlay : PoseTrackPlay
    {
        private const float FAR_AIM = 16f;

        private const float AIM_HEIGHT = 1f;

        protected MobTrackPlay(string label, MobStandBody body) : base(label)
        {
            Body = body;
        }

        public MobStandBody Body { get; }

        public override float PreviewFocusHeight => Body.PreviewFocusHeight;

        public override IPosePreviewStand CreatePreviewStand(IWorld world)
        {
            return new MobPosePreviewStand(this, world);
        }

        public virtual void Write(uint tick, uint startTick, Transform root, ref MobStandFrame frame)
        {
            float3 ahead = (float3)root.position + new float3(0f, AIM_HEIGHT, 0f) + (float3)root.forward * FAR_AIM;
            frame = new MobStandFrame
            {
                IsAlert = true
            };
            frame.IsGrounded = true;
            frame.AimPoint = ahead;
            frame.LookPoint = ahead;

            int actionTick = (int)tick - (int)startTick;

            if (TryGetPhaseAt(actionTick, out PosePhaseMark phase))
                WritePhase(phase, startTick, ref frame);
        }

        protected abstract void WritePhase(in PosePhaseMark phase, uint startTick, ref MobStandFrame frame);
    }
}
