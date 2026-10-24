using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class BellyLayer : IPoseLayer
    {
        private readonly BellyMotion _motion;

        public BellyLayer(BellyMotion motion)
        {
            _motion = motion;
        }

        public PoseLayerKind Kind => PoseLayerKind.Belly;

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            Transform belly = bone == CreatureBone.Belly ? frame.Rig.BoneOf(bone) : null;
            Transform parent = belly != null ? belly.parent : null;

            if (parent == null)
                return false;

            Vector3 offsetInParent = parent.InverseTransformVector(Vector3.up * _motion.Offset);
            target = new BoneTarget(offsetInParent, true, Quaternion.identity, true, BoneTarget.FULL_WEIGHT, true, true, true);

            return true;
        }
    }
}
