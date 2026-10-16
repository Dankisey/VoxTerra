using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    /// <summary>Ставит навешенный объект на кость по смещению и повороту, заданным в осях персонажа.</summary>
    /// <remarks>
    /// Каталоги частей и оружия набираются в осях персонажа: смещение «наружу» читается в них, а в осях кости
    /// предплечья нет. Класс общий у тела, оружия и существ: две копии одной арифметики разъедутся на знаке.
    /// </remarks>
    public static class BonePlacement
    {
        /// <summary><paramref name="boneRest"/> — поворот кости в позе покоя.</summary>
        public static void Apply(Transform target, Transform bone, Quaternion boneRest, Vector3 offset, Vector3 rotation)
        {
            Quaternion inverseRest = Quaternion.Inverse(boneRest);

            target.SetParent(bone, false);
            target.localRotation = inverseRest * Quaternion.Euler(rotation);
            target.localPosition = inverseRest * offset;
        }

        /// <summary>Ставит кость в точку мира с курсом и наклоном носка — так стоят стопы и кисти процедурного слоя.</summary>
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
