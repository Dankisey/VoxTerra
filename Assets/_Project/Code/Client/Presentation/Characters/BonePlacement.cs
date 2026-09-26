using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Ставит навешенный объект на кость по смещению и повороту, заданным в осях персонажа.
    /// </summary>
    /// <remarks>
    /// <b>Зачем перевод.</b> Каталог частей и каталог оружия набираются в осях персонажа —
    /// Y вверх, Z вперёд, — потому что только так их можно осмысленно заполнить руками:
    /// «сдвинуть на 6 см наружу» читается, а то же самое в системе координат кости
    /// предплечья, где «вверх» смотрит вдоль руки, — нет. Кость живёт в своих осях,
    /// и разницу гасит поза покоя, которую вью снимает в <c>Awake</c>.
    ///
    /// Класс общий у частей тела и у оружия сознательно: это одна и та же арифметика,
    /// и две её копии рано или поздно разъедутся на знаке.
    /// </remarks>
    public static class BonePlacement
    {
        /// <summary>Вешает объект на кость. <paramref name="boneRest"/> — поворот кости в позе покоя.</summary>
        public static void Apply(Transform target, Transform bone, Quaternion boneRest, Vector3 offset, Vector3 rotation)
        {
            Quaternion inverseRest = Quaternion.Inverse(boneRest);

            target.SetParent(bone, false);
            target.localRotation = inverseRest * Quaternion.Euler(rotation);
            target.localPosition = inverseRest * offset;
        }

        /// <summary>
        /// Ставит кость в точку мира с курсом и наклоном носка — так стоят стопы и кисти,
        /// которые ведёт процедурный слой.
        /// </summary>
        /// <remarks>
        /// Поворот собирается поверх позы покоя кости: курс и наклон заданы в осях существа,
        /// а у кости свои оси. Общий у персонажа и у существ, потому что стопа четвероногого
        /// ставится ровно той же арифметикой.
        /// </remarks>
        public static void PlaceInWorld(CharacterRigView rig, CreatureBone bone, float3 point, float yaw, float pitch)
        {
            Transform boneTransform = rig.BoneOf(bone);

            if (boneTransform == null)
                return;

            boneTransform.SetPositionAndRotation(point, TargetRotationOf(rig, bone, yaw, pitch));
        }

        /// <summary>Мировой поворот кости с заданным курсом и наклоном поверх её позы покоя.</summary>
        public static Quaternion TargetRotationOf(CharacterRigView rig, CreatureBone bone, float yaw, float pitch)
        {
            quaternion orientation = math.mul(quaternion.RotateY(yaw), quaternion.RotateX(pitch));

            return math.mul(orientation, rig.RestRotationOf(bone));
        }
    }
}
