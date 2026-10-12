using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Оси рукоятки, снятые с общего игрового перевода точек: масштаб, земля, стойка стопы и прицел.</summary>
    /// <remarks>Стенд имеет плоскую землю. Матрица запоминается на начале перетаскивания, чтобы пересборка модели не сдвигала рукоятку.</remarks>
    public readonly struct PoseTrackPreviewSpace
    {
        private readonly Matrix4x4 _toWorld;
        private readonly Matrix4x4 _toAuthored;

        public PoseTrackPreviewSpace(PoseSpace space, PosePart part, in HumanoidPoseFrame frame, in PoseTrackAim aim)
        {
            TrackPointFinder points = new TrackPointFinder();
            points.AimAt(aim);
            float side = part == PosePart.LeftFoot ? -1f : 1f;
            Vector3 origin = PointOf(points, space, Vector3.zero, side, frame);
            Vector3 right = PointOf(points, space, Vector3.right, side, frame) - origin;
            Vector3 up = PointOf(points, space, Vector3.up, side, frame) - origin;
            Vector3 forward = PointOf(points, space, Vector3.forward, side, frame) - origin;
            Matrix4x4 matrix = Matrix4x4.identity;
            matrix.SetColumn(0, new Vector4(right.x, right.y, right.z, 0f));
            matrix.SetColumn(1, new Vector4(up.x, up.y, up.z, 0f));
            matrix.SetColumn(2, new Vector4(forward.x, forward.y, forward.z, 0f));
            matrix.SetColumn(3, new Vector4(origin.x, origin.y, origin.z, 1f));
            _toWorld = matrix;
            _toAuthored = matrix.inverse;
        }

        public Vector3 WorldPoint(Vector3 authored)
        {
            return _toWorld.MultiplyPoint3x4(authored);
        }

        public Vector3 AuthoredPoint(Vector3 world)
        {
            return _toAuthored.MultiplyPoint3x4(world);
        }

        private static Vector3 PointOf(TrackPointFinder points, PoseSpace space, Vector3 point, float side, in HumanoidPoseFrame frame)
        {
            PosePartSample sample = new PosePartSample(space, point, 0f, 0f, Vector3.up, 0f, 1f, false, false);

            return points.PointOf(sample, side, frame);
        }
    }
}
