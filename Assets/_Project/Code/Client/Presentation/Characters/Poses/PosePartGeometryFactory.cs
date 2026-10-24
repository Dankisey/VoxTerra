using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class PosePartGeometryFactory
    {
        public PosePartGeometry Of(PosePartMotion motion)
        {
            if (motion == null)
                return default;
            return new PosePartGeometry(
                motion.Anchor,
                motion.PointFrame,
                motion.RotationFrame,
                motion.PointScale,
                motion.ReachMode,
                motion.Pivot,
                motion.LeanInputShare,
                motion.AxisY,
                motion.GravityY,
                motion.AnkleBack,
                motion.ReachDistance,
                motion.ToAnchor,
                motion.FromFallback,
                motion.HeadMode,
                motion.YieldsToWalking
            );
        }
    }
}
