using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Ставит кость в целевую позу с весом: единица — точно в цель, меньше — смесь с тем, что на кости уже стоит.</summary>
    /// <remarks>Смесь идёт от текущей позы кости, поэтому поза действия ложится поверх процедурной и уходит с неё плавно.</remarks>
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

        /// <summary>Ставит кость в точку мира с курсом и наклоном в осях существа.</summary>
        /// <remarks>Наклон носка — до позы покоя, в осях персонажа: в осях кости его пришлось бы искать вручную.</remarks>
        public static void PlaceTowards(CharacterRigView rig, CreatureBone bone, float3 point, float yaw, float pitch, float weight)
        {
            Transform boneTransform = rig.BoneOf(bone);

            if (boneTransform == null)
                return;

            Quaternion rotation = BonePlacement.TargetRotationOf(rig, bone, yaw, pitch);
            MoveTowards(boneTransform, (Vector3)point, rotation, weight);
        }
    }
}
