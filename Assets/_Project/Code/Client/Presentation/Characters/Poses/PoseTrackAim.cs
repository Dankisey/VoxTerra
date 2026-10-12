using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Куда смотрит прицел дорожки: на что повернуть части в <see cref="PoseSpace.Aim"/>.</summary>
    public readonly struct PoseTrackAim
    {
        public PoseTrackAim(Quaternion rotation, float yaw)
        {
            IsSet = true;
            Rotation = rotation;
            Yaw = yaw;
        }

        /// <summary>Прицела нет — пространство прицела совпадает с телом.</summary>
        public bool IsSet { get; }

        /// <summary>Мировой поворот всей позы на линию прицела.</summary>
        public Quaternion Rotation { get; }

        /// <summary>Курс прицела, радианы: на него поворачивается корпус.</summary>
        public float Yaw { get; }
    }
}
