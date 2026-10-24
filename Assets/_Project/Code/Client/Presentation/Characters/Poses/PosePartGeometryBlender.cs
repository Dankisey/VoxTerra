using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class PosePartGeometryBlender
    {
        public PosePartGeometry Blend(in PosePartGeometry first, in PosePartGeometry second, float share)
        {
            if (share <= 0f)
                return first;
            if (share >= 1f)
                return second;
            return new PosePartGeometry(
                first.Anchor,
                first.PointFrame,
                first.RotationFrame,
                first.PointScale,
                first.ReachMode,
                first.Pivot,
                math.lerp(first.LeanInputShare, second.LeanInputShare, share),
                Vector3.Lerp(first.AxisY, second.AxisY, share),
                math.lerp(first.GravityY, second.GravityY, share),
                math.lerp(first.AnkleBack, second.AnkleBack, share),
                math.lerp(first.ReachDistance, second.ReachDistance, share),
                first.ToAnchor,
                first.FromFallback,
                first.HeadMode,
                first.YieldsToWalking
            );
        }
    }
}
