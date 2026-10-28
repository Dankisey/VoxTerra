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

            bool isTailBone = bone == CreatureBone.Tail || bone == CreatureBone.TailMiddle || bone == CreatureBone.TailTip;

            if (isTailBone == false)
                return false;

            Quaternion turn = bone switch
            {
                CreatureBone.TailMiddle => _motion.MiddleTurnInBodyAxes,
                CreatureBone.TailTip => _motion.TipTurnInBodyAxes,
                _ => _motion.TurnInBodyAxes
            };
            Quaternion rest = frame.Rig.RestRotationOf(bone);
            Quaternion localTurn = Quaternion.Inverse(rest) * turn * rest;
            Quaternion rotation = frame.Rig.RestLocalRotationOf(bone) * localTurn;

            bool isHumanoidChain = frame.HasHumanoidPose && frame.Rig.HasTailChainParts;

            if (isHumanoidChain)
            {
                target = ChainTarget(bone, rotation, frame);

                return true;
            }

            target = new BoneTarget(Vector3.zero, false, rotation, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true);

            return true;
        }

        private BoneTarget ChainTarget(CreatureBone bone, Quaternion rotation, in PoseFrame frame)
        {
            if (bone != CreatureBone.Tail)
            {
                float straightShare = Mathf.Max(_motion.SeatedWeight, _motion.GlideWeight);
                Quaternion straight = frame.Rig.RestLocalRotationOf(bone);
                rotation = Quaternion.Slerp(rotation, straight, straightShare);

                return new BoneTarget(Vector3.zero, false, rotation, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true);
            }

            Transform hips = frame.Rig.BoneOf(CreatureBone.Hips);
            Transform chest = frame.Rig.BoneOf(CreatureBone.UpperChest);
            Vector3 torsoUp = (chest.position - hips.position).normalized;
            Quaternion worldRotation = hips.rotation * rotation;

            if (_motion.GlideWeight > 0f)
            {
                Vector3 right = chest.rotation * Quaternion.Inverse(frame.Rig.RestRotationOf(CreatureBone.UpperChest)) * Vector3.right;
                Vector3 tailUp = Vector3.Cross(torsoUp, right).normalized;
                Quaternion alongBody = Quaternion.LookRotation(torsoUp, tailUp);
                Quaternion gliding = alongBody * frame.Rig.RestRotationOf(bone);
                worldRotation = Quaternion.Slerp(worldRotation, gliding, _motion.GlideWeight);
            }

            TailAnimationSettings settings = frame.Settings.Body.Tail;
            Quaternion seated = frame.RigTransform.rotation * Quaternion.AngleAxis(settings.ChainSeatedPitchDegrees, Vector3.right)
                * frame.Rig.RestRotationOf(bone);
            worldRotation = Quaternion.Slerp(worldRotation, seated, _motion.SeatedWeight);
            rotation = Quaternion.Inverse(hips.rotation) * worldRotation;
            Vector3 position = frame.Rig.RestLocalPositionOf(bone);
            Vector3 slide = torsoUp * (settings.ChainSeatedRootSlide * frame.Scale * _motion.SeatedWeight);
            position += hips.InverseTransformVector(slide);

            return new BoneTarget(position, true, rotation, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true);
        }
    }
}
