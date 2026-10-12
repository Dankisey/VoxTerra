using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Поворот части из её наклона и скрутки: сначала курс, потом наклон.</summary>
    /// <remarks>Статика — чистая формула, общая для всех частей, которые ставит дорожка.</remarks>
    public static class PartTurn
    {
        public const float WHOLE = 1f;

        /// <param name="share">Доля угла: позвоночник получает часть наклона корпуса, грудь — весь.</param>
        public static Quaternion Of(in PosePartSample sample, float share)
        {
            if (sample.IsPosed == false)
                return Quaternion.identity;

            return math.mul(
                quaternion.RotateY(math.radians(sample.TwistDegrees) * share),
                quaternion.RotateX(math.radians(sample.LeanDegrees) * share)
            );
        }

        /// <summary>Мировой поворот кости: поворот части в осях тела поверх её позы покоя.</summary>
        public static Quaternion InBody(in HumanoidPoseFrame frame, Quaternion turn, CreatureBone bone)
        {
            return frame.RigTransform.rotation * turn * frame.Rig.RestRotationOf(bone);
        }
    }
}
