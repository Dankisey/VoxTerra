using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public static class BonePlacement
    {
        public static void Apply(Transform target, Transform bone, Quaternion boneRest, Vector3 offset, Vector3 rotation)
        {
            Quaternion inverseRest = Quaternion.Inverse(boneRest);

            target.SetParent(bone, false);
            target.localRotation = inverseRest * Quaternion.Euler(rotation);
            target.localPosition = inverseRest * offset;
        }

        public static void PlaceInWorld(CreatureRigView rig, CreatureBone bone, float3 point, float yaw, float pitch)
        {
            Transform boneTransform = rig.BoneOf(bone);

            if (boneTransform == null)
                return;

            boneTransform.SetPositionAndRotation(point, TargetRotationOf(rig, bone, yaw, pitch));
        }

        public static Quaternion TargetRotationOf(CreatureRigView rig, CreatureBone bone, float yaw, float pitch)
        {
            quaternion orientation = math.mul(quaternion.RotateY(yaw), quaternion.RotateX(pitch));

            return math.mul(orientation, rig.RestRotationOf(bone));
        }
    }
}
