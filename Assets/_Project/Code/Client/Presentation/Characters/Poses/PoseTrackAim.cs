using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public readonly struct PoseTrackAim
    {
        public PoseTrackAim(Quaternion rotation, float yaw)
        {
            IsSet = true;
            Rotation = rotation;
            Yaw = yaw;
        }

        public bool IsSet { get; }

        public Quaternion Rotation { get; }

        public float Yaw { get; }
    }
}
