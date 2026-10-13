using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Сценарий продвигает ноги до сборки; запрос цели читает текущую позу без переходов.</summary>
    internal abstract class FootPlacementScenario : IHumanoidPoseLayer
    {
        private const int LEFT = 0;
        private const int RIGHT = 1;

        private readonly FootPlacementMemory _memory;

        protected FootPlacementScenario(FootPlacementMemory memory)
        {
            _memory = memory;
        }

        public HumanoidPoseLayerKind Kind => HumanoidPoseLayerKind.Stepper;
        public abstract FootPlacementMode Mode { get; }

        public abstract void Advance(in FootPlacementFrame frame);

        public virtual bool TryGetTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool isLeft = bone == CreatureBone.LeftFoot;

            if (isLeft == false && bone != CreatureBone.RightFoot)
                return false;

            int leg = isLeft ? LEFT : RIGHT;
            FootState foot = _memory.StateOf(leg);
            float dodgeTrail = frame.Settings.Pose.DodgeFootTrail * frame.Body.Scale;
            float3 position = DodgePose.TrailingFoot(foot.Rendered, frame.Input.Action.DodgeYaw, frame.DodgePoseShare, dodgeTrail);
            Quaternion rotation = BonePlacement.TargetRotationOf(frame.Rig, bone, foot.RenderedYaw, foot.Pitch);
            target = BoneTarget.Place((Vector3)position, rotation, BoneTarget.FULL_WEIGHT);

            return true;
        }
    }
}
