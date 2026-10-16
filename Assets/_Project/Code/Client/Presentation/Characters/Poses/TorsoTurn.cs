using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Наклон и скрутка корпуса позы: абсолютные повороты позвоночника и груди.</summary>
    /// <remarks>
    /// На позвоночник и грудь, а не на таз: таз держит ноги, и его разворот увёл бы стопы с земли.
    /// Статика — чистая формула, общая для слоёв удара и лука и позы гоблина.
    /// </remarks>
    public static class TorsoTurn
    {
        /// <summary>Доля угла на позвоночнике. Грудь — вершина цепочки и получает весь угол.</summary>
        /// <remarks>Меш торса берёт среднее позвоночника и груди: при меньших долях скрутка почти не видна.</remarks>
        public const float SPINE_SHARE = 0.5f;

        public const float CHEST_SHARE = 1f;

        /// <summary>Доля угла для кости корпуса; у остальных костей поворота корпуса нет.</summary>
        public static bool TryGetShare(CreatureBone bone, out float share)
        {
            switch (bone)
            {
                case CreatureBone.Spine:
                    share = SPINE_SHARE;

                    return true;

                case CreatureBone.Chest:
                    share = CHEST_SHARE;

                    return true;

                default:
                    share = 0f;

                    return false;
            }
        }

        public static Quaternion RotationOf(CreatureRigView rig, CreatureBone bone, float bodyYaw, float leanDegrees, float twistDegrees, float share)
        {
            quaternion orientation = math.mul(
                quaternion.RotateY(bodyYaw + math.radians(twistDegrees) * share),
                quaternion.RotateX(math.radians(leanDegrees) * share)
            );

            return math.mul(orientation, rig.RestRotationOf(bone));
        }
    }
}
