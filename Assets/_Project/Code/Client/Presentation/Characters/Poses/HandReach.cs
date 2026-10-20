using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Точка мира, к которой кисть тянется вместо своей дорожки, и доля этого тяготения.</summary>
    /// <remarks>
    /// Видимой руки нет, поэтому длина кости не потолок: кисть доходит до точки, даже если для этого тянется дальше кости.
    /// Единица — кисть ровно в точке.
    /// </remarks>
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
