using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public readonly struct PosePartGeometry
    {
        internal PosePartGeometry(
            PoseAnchor anchor, PosePointFrame pointFrame, PosePointFrame rotationFrame, PosePointScale pointScale,
            PoseReachMode reachMode, PosePointPivot pivot, float leanInputShare, Vector3 axisY,
            float gravityY, float ankleBack, float reachDistance,
            PoseAnchor toAnchor, PosePointFallback fromFallback, PoseHeadMode headMode, bool yieldsToWalking
        )
        {
            Anchor = anchor;
            PointFrame = pointFrame;
            RotationFrame = rotationFrame;
            PointScale = pointScale;
            ReachMode = reachMode;
            Pivot = pivot;
            LeanInputShare = leanInputShare;
            AxisY = axisY;
            GravityY = gravityY;
            AnkleBack = ankleBack;
            ReachDistance = reachDistance;
            ToAnchor = toAnchor;
            FromFallback = fromFallback;
            HeadMode = headMode;
            YieldsToWalking = yieldsToWalking;
        }

        public PoseAnchor Anchor { get; }
        public PosePointFrame PointFrame { get; }
        public PosePointFrame RotationFrame { get; }
        public PosePointScale PointScale { get; }
        public PoseReachMode ReachMode { get; }
        public PosePointPivot Pivot { get; }
        public float LeanInputShare { get; }
        public Vector3 AxisY { get; }
        public float GravityY { get; }
        public float AnkleBack { get; }
        public float ReachDistance { get; }
        public PoseAnchor ToAnchor { get; }
        public PosePointFallback FromFallback { get; }
        public PoseHeadMode HeadMode { get; }

        public bool YieldsToWalking { get; }

        public bool CanBlendWith(in PosePartGeometry other)
        {
            return Anchor == other.Anchor && PointFrame == other.PointFrame && RotationFrame == other.RotationFrame
                && PointScale == other.PointScale && ReachMode == other.ReachMode && Pivot == other.Pivot
                && ToAnchor == other.ToAnchor && FromFallback == other.FromFallback && HeadMode == other.HeadMode
                && YieldsToWalking == other.YieldsToWalking
                && (ReachDistance > 0f) == (other.ReachDistance > 0f);
        }
    }
    }
