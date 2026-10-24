using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public static class BoneBlender
    {
        public const float FULL_WEIGHT = 1f;

        public static void MoveTowards(Transform bone, Vector3 position, Quaternion rotation, float weight)
        {
            if (weight >= FULL_WEIGHT)
            {
                bone.SetPositionAndRotation(position, rotation);

                return;
            }

            bone.SetPositionAndRotation(
                Vector3.Lerp(bone.position, position, weight),
                Quaternion.Slerp(bone.rotation, rotation, weight)
            );
        }

        public static void TurnTowards(Transform bone, Quaternion rotation, float weight)
        {
            bone.rotation = weight >= FULL_WEIGHT ? rotation : Quaternion.Slerp(bone.rotation, rotation, weight);
        }

        public static void PlaceTowards(CreatureRigView rig, CreatureBone bone, float3 point, float yaw, float pitch, float weight)
        {
            Transform boneTransform = rig.BoneOf(bone);

            if (boneTransform == null)
                return;

            Quaternion rotation = BonePlacement.TargetRotationOf(rig, bone, yaw, pitch);
            MoveTowards(boneTransform, (Vector3)point, rotation, weight);
        }
    }
}
