using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public sealed class BoneBlender
    {
        public const float FULL_WEIGHT = 1f;
        private readonly BonePlacement _bonePlacement;

        public BoneBlender(BonePlacement bonePlacementDependency)
        {
            _bonePlacement = bonePlacementDependency;
        }

        public void MoveTowards(Transform bone, Vector3 position, Quaternion rotation, float weight)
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

        public void TurnTowards(Transform bone, Quaternion rotation, float weight)
        {
            bone.rotation = weight >= FULL_WEIGHT ? rotation : Quaternion.Slerp(bone.rotation, rotation, weight);
        }

        public void PlaceTowards(CreatureRigView rig, CreatureBone bone, float3 point, float yaw, float pitch, float weight)
        {
            Transform boneTransform = rig.BoneOf(bone);

            if (boneTransform == null)
                return;

            Quaternion rotation = _bonePlacement.TargetRotationOf(rig, bone, yaw, pitch);
            MoveTowards(boneTransform, (Vector3)point, rotation, weight);
        }
    }
}
