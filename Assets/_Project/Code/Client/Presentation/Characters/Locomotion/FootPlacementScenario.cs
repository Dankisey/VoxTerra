using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <summary>Сценарий продвигает ноги до сборки; запрос цели читает текущую позу без переходов.</summary>
    internal abstract class FootPlacementScenario : IPoseLayer
    {
        private readonly FootPlacementMemory _memory;

        protected FootPlacementScenario(FootPlacementMemory memory)
        {
            _memory = memory;
        }

        public PoseLayerKind Kind => PoseLayerKind.Stepper;
        public abstract FootPlacementMode Mode { get; }

        public abstract void Advance(in FootPlacementFrame frame);

        public virtual bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            int leg = _memory.LegOf(bone);

            if (leg < 0)
                return false;

            FootState foot = _memory.StateOf(leg);
            float3 position = foot.Rendered;

            if (frame.HasHumanoidPose)
            {
                float dodgeTrail = frame.Settings.Pose.DodgeFootTrail * frame.Body.Scale;
                position = DodgePose.TrailingFoot(foot.Rendered, frame.Input.Action.DodgeYaw, frame.DodgePoseShare, dodgeTrail);
            }
            Quaternion rotation = BonePlacement.TargetRotationOf(frame.Rig, bone, foot.RenderedYaw, foot.Pitch);
            target = BoneTarget.Place((Vector3)position, rotation, BoneTarget.FULL_WEIGHT);

            return true;
        }
    }
}
