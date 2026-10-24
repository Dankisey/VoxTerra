using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public readonly struct HandReach
    {
        public HandReach(Vector3 point, float weight)
        {
            Point = point;
            Weight = weight;
        }

        public static HandReach None => default(HandReach);

        public Vector3 Point { get; }

        public float Weight { get; }

        public bool IsReaching => Weight > 0f;
    }
}
