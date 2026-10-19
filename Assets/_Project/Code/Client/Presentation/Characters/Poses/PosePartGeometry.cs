using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Геометрия выборки по значению: числовые параметры смешиваются без копирования ассета.</summary>
    public readonly struct PosePartGeometry
    {
        private PosePartGeometry(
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

        /// <summary>Стопа поднята только ради веса удара: пока тело идёт, её ведёт шагатель.</summary>
        public bool YieldsToWalking { get; }

        public bool CanBlendWith(in PosePartGeometry other)
        {
            return Anchor == other.Anchor && PointFrame == other.PointFrame && RotationFrame == other.RotationFrame
                && PointScale == other.PointScale && ReachMode == other.ReachMode && Pivot == other.Pivot
                && ToAnchor == other.ToAnchor && FromFallback == other.FromFallback && HeadMode == other.HeadMode
                && YieldsToWalking == other.YieldsToWalking
                && (ReachDistance > 0f) == (other.ReachDistance > 0f);
        }

        public static PosePartGeometry Of(PosePartMotion motion)
        {
            if (motion == null)
                return default;

            return new PosePartGeometry(
                motion.Anchor, motion.PointFrame, motion.RotationFrame, motion.PointScale, motion.ReachMode,
                motion.Pivot, motion.LeanInputShare, motion.AxisY, motion.GravityY, motion.AnkleBack, motion.ReachDistance,
                motion.ToAnchor, motion.FromFallback, motion.HeadMode, motion.YieldsToWalking
            );
        }

        public static PosePartGeometry Blend(in PosePartGeometry first, in PosePartGeometry second, float share)
        {
            if (share <= 0f)
                return first;

            if (share >= 1f)
                return second;

            return new PosePartGeometry(
                first.Anchor, first.PointFrame, first.RotationFrame, first.PointScale, first.ReachMode, first.Pivot,
                math.lerp(first.LeanInputShare, second.LeanInputShare, share),
                Vector3.Lerp(first.AxisY, second.AxisY, share),
                math.lerp(first.GravityY, second.GravityY, share),
                math.lerp(first.AnkleBack, second.AnkleBack, share),
                math.lerp(first.ReachDistance, second.ReachDistance, share),
                first.ToAnchor, first.FromFallback, first.HeadMode, first.YieldsToWalking
            );
        }
    }
}
