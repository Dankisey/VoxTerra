using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Цель до смешивания с нижней позой: владелец мира проверяет хват и память по той же досягаемости.</summary>
    public readonly struct PosePointTarget
    {
        public PosePointTarget(Vector3 requestedPoint, Vector3 limitedPoint, Vector3 toSurface, Vector3 joint, float reach)
        {
            RequestedPoint = requestedPoint;
            LimitedPoint = limitedPoint;
            ToSurface = toSurface;
            Joint = joint;
            Reach = reach;
        }

        public Vector3 RequestedPoint { get; }
        public Vector3 LimitedPoint { get; }
        public Vector3 ToSurface { get; }
        public Vector3 Joint { get; }
        public float Reach { get; }
    }
}
