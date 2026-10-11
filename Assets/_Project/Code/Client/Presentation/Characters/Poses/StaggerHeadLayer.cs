using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Круговое покачивание головы в прерывании — добавка поворота в осях головы поверх любой позы.</summary>
    public sealed class StaggerHeadLayer : IHumanoidPoseLayer
    {
        private readonly StaggerHeadMotion _motion;

        public StaggerHeadLayer(StaggerHeadMotion motion)
        {
            _motion = motion;
        }

        public HumanoidPoseLayerKind Kind => HumanoidPoseLayerKind.StaggerHead;

        public bool TryGetTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool isHead = bone == CreatureBone.Head;

            if (isHead == false || _motion.TryGetTurn(frame.Rig, out Quaternion turn) == false)
                return false;

            target = BoneTarget.AddTurnInBoneAxes(turn);

            return true;
        }
    }
}
