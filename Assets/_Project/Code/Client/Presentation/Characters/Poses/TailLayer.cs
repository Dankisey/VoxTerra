using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class TailLayer : IPoseLayer
    {
        private readonly TailMotion _motion;

        public TailLayer(TailMotion motion)
        {
            _motion = motion;
        }

        public PoseLayerKind Kind => PoseLayerKind.Tail;

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (bone != CreatureBone.Tail)
                return false;

            Quaternion rest = frame.Rig.RestRotationOf(bone);
            Quaternion localTurn = Quaternion.Inverse(rest) * _motion.TurnInBodyAxes * rest;
            Quaternion rotation = frame.Rig.RestLocalRotationOf(bone) * localTurn;
            target = new BoneTarget(Vector3.zero, false, rotation, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true);

            return true;
        }
    }
}
