using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class StaggerHeadLayer : IPoseLayer
    {
        private readonly StaggerHeadMotion _motion;

        public StaggerHeadLayer(StaggerHeadMotion motion)
        {
            _motion = motion;
        }

        public PoseLayerKind Kind => PoseLayerKind.StaggerHead;

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool isHead = bone == CreatureBone.Head;

            if (isHead == false || _motion.TryGetTurn(frame.Rig, out Quaternion turn) == false)
                return false;

            target = new BoneTarget(UnityEngine.Vector3.zero, false, turn, true, BoneTarget.FULL_WEIGHT, true, true);

            return true;
        }
    }
}
