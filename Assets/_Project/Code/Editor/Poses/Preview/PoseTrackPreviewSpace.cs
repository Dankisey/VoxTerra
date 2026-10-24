using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Locomotion;

namespace _Project.Code.Editor.Poses.Preview
{
    public readonly struct PoseTrackPreviewSpace
    {
        private readonly Matrix4x4 _toWorld;
        private readonly Matrix4x4 _toAuthored;
        private readonly PoseAnchorSpace _anchor;
        private readonly PoseAnchorSpace _toAnchor;
        private readonly PoseAnchorSpace _arcAnchor;
        private readonly bool _hasAnchor;

        public PoseTrackPreviewSpace(PoseAnchorSpace anchor)
        {
            _anchor = anchor;
            _toAnchor = anchor;
            _arcAnchor = anchor;
            _hasAnchor = true;
            _toWorld = Matrix4x4.identity;
            _toAuthored = Matrix4x4.identity;
        }

        public PoseTrackPreviewSpace(PoseAnchorSpace from, PoseAnchorSpace to, PoseAnchorSpace arc)
        {
            _anchor = from;
            _toAnchor = to;
            _arcAnchor = arc;
            _hasAnchor = true;
            _toWorld = Matrix4x4.identity;
            _toAuthored = Matrix4x4.identity;
        }

        public PoseTrackPreviewSpace(PoseSpace space, PosePart part, in PoseFrame frame, in PoseTrackAim aim) : this()
        {
            _anchor = default(PoseAnchorSpace);
            _toAnchor = default;
            _arcAnchor = default;
            _hasAnchor = false;
            TrackPointFinder points = new TrackPointFinder(
                pairGroundProbeDependency: new PairGroundProbe(footGroundQueryDependency: new FootGroundQuery(), footReachDependency: new FootReach())
            );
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
            return _hasAnchor ? _anchor.PointOf(authored) : _toWorld.MultiplyPoint3x4(authored);
        }

        public Vector3 WorldPoint(Vector3 authored, PoseTrackKey key)
        {
            return _hasAnchor ? AnchorOf(key).PointOf(authored) : WorldPoint(authored);
        }

        public Vector3 WorldPoint(in PosePartSample sample)
        {
            return _hasAnchor
                ? _anchor.PointOf(sample)
                : WorldPoint(sample.Point) + (Vector3)sample.WorldPointAddition + (Vector3)sample.WorldLegsAddition;
        }

        public Vector3 AuthoredPoint(Vector3 world)
        {
            return _hasAnchor ? _anchor.AuthoredPointOf(world) : _toAuthored.MultiplyPoint3x4(world);
        }

        public Vector3 AuthoredPoint(Vector3 world, PoseTrackKey key)
        {
            return _hasAnchor ? AnchorOf(key).AuthoredPointOf(world) : AuthoredPoint(world);
        }

        private PoseAnchorSpace AnchorOf(PoseTrackKey key)
        {
            return key switch
            {
                PoseTrackKey.To => _toAnchor,
                PoseTrackKey.Arc => _arcAnchor,
                _ => _anchor
            };
        }

        private Vector3 PointOf(TrackPointFinder points, PoseSpace space, Vector3 point, float side, in PoseFrame frame)
        {
            PosePartSample sample = new PosePartSample(space, point, 0f, 0f, Vector3.up, 0f, 1f, false, false,
                posePartGeometryFactoryDependency: new PosePartGeometryFactory()
            );

            return points.PointOf(sample, side, frame);
        }
    }
}
