using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    /// <remarks>
    /// Вынесены из <see cref="CreatureRigView"/>: вью общее для любого существа, а торса и руки у четвероногого нет;
    /// таких кости дают ноль. Длины в осях вью: масштаб корня выводится из высоты формы, и мировая длина уехала бы с ним.
    /// </remarks>
    public readonly struct HumanRestSizes
    {
        private const float NO_LENGTH = 0f;

        /// <summary>Длина отрезка <c>Hips</c>→<c>UpperChest</c>. По ней тянется торс.</summary>
        public readonly float TorsoLength;

        /// <summary>Высота щиколотки над ступнями: шагатель ищет грунт, а ставит кость на высоту стопы выше.</summary>
        public readonly float AnkleHeight;

        /// <summary>Таз: присед считается от него, а не от прошлого кадра, иначе копился бы.</summary>
        public readonly Vector3 HipsPosition;

        /// <summary>Левый плечевой сустав: кисть подвешена к плечу, а не к корню.</summary>
        public readonly Vector3 ShoulderPosition;

        public readonly float ArmLength;

        private HumanRestSizes(float torsoLength, float ankleHeight, Vector3 hipsPosition, Vector3 shoulderPosition, float armLength)
        {
            TorsoLength = torsoLength;
            AnkleHeight = ankleHeight;
            HipsPosition = hipsPosition;
            ShoulderPosition = shoulderPosition;
            ArmLength = armLength;
        }

        public static HumanRestSizes Of(CreatureRigView rig)
        {
            Vector3 hips = rig.RestPositionOf(CreatureBone.Hips);
            Vector3 shoulder = rig.RestPositionOf(CreatureBone.LeftUpperArm);
            float ankleHeight = rig.RestPositionOf(CreatureBone.LeftFoot).y;
            float torsoLength = LengthBetween(rig, CreatureBone.Hips, CreatureBone.UpperChest);
            float armLength = LengthBetween(rig, CreatureBone.LeftUpperArm, CreatureBone.LeftHand);

            return new HumanRestSizes(torsoLength, ankleHeight, hips, shoulder, armLength);
        }

        private static float LengthBetween(CreatureRigView rig, CreatureBone from, CreatureBone to)
        {
            bool hasBoth = rig.BoneOf(from) != null && rig.BoneOf(to) != null;

            return hasBoth
                ? Vector3.Distance(rig.RestPositionOf(from), rig.RestPositionOf(to))
                : NO_LENGTH;
        }
    }
}
