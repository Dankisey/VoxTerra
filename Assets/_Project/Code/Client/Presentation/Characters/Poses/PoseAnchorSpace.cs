using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public readonly struct PoseAnchorSpace
    {
        private readonly Matrix4x4 _pointMatrix;
        private readonly Matrix4x4 _inversePointMatrix;
        private readonly Quaternion _rotation;
        private readonly Quaternion _restRotation;
        private readonly Vector3 _sourcePoint;
        private readonly Quaternion _sourceRotation;
        private readonly Vector3 _joint;
        private readonly Vector3 _pivot;
        private readonly float _reach;
        private readonly float _weight;
        private readonly float _legsWeight;
        private readonly float _scale;
        private readonly float _leanInput;
        private readonly PoseReachMode _reachMode;
        private readonly bool _keepsResultWithinReach;
        private readonly Matrix4x4 _authoredMatrix;
        private readonly Vector3 _fromOrigin;
        private readonly Vector3 _toOrigin;
        private readonly Vector3 _fromSurface;
        private readonly Vector3 _toSurface;
        private readonly bool _hasFromContact;
        private readonly PosePointFallback _fromFallback;
        private readonly FootReach _footReach;
        private readonly WallLimbReach _wallLimbReach;

        public PoseAnchorSpace(
            Matrix4x4 pointMatrix,
            Quaternion rotation,
            Quaternion restRotation,
            Vector3 sourcePoint,
            Quaternion sourceRotation,
            Vector3 joint,
            Vector3 pivot,
            float reach,
            float weight,
            float legsWeight,
            float scale,
            float leanInput,
            PoseReachMode reachMode,
            FootReach footReachDependency,
            WallLimbReach wallLimbReachDependency,
            PoseAnchorPoint? fromAnchor = null,
            PoseAnchorPoint? toAnchor = null,
            PosePointFallback fromFallback = PosePointFallback.Reject,
            PoseTrackKey key = PoseTrackKey.From,
            Vector3? fromKeyPoint = null,
            bool keepsResultWithinReach = false
        )
        {
            _keepsResultWithinReach = keepsResultWithinReach;
            _footReach = footReachDependency;
            _wallLimbReach = wallLimbReachDependency;
            _pointMatrix = pointMatrix;
            _fromOrigin = fromAnchor?.Position ?? (Vector3)pointMatrix.GetColumn(3);
            _toOrigin = toAnchor?.Position ?? _fromOrigin;
            _fromSurface = fromAnchor?.ToSurface ?? Vector3.zero;
            _toSurface = toAnchor?.ToSurface ?? _fromSurface;
            _hasFromContact = fromAnchor?.HasContact ?? true;
            _fromFallback = fromFallback;
            Vector3 arcFromOrigin = _fromOrigin;

            if (_hasFromContact == false && fromFallback == PosePointFallback.PoseBeneath && fromKeyPoint.HasValue)
                arcFromOrigin = sourcePoint - pointMatrix.MultiplyVector(fromKeyPoint.Value);

            Vector3 authoredOrigin = key switch
            {
                PoseTrackKey.To => _toOrigin,
                PoseTrackKey.Arc => Vector3.Lerp(arcFromOrigin, _toOrigin, 0.5f),
                _ => _fromOrigin
            };
            Matrix4x4 authoredMatrix = pointMatrix;
            authoredMatrix.SetColumn(3, new Vector4(authoredOrigin.x, authoredOrigin.y, authoredOrigin.z, 1f));
            _authoredMatrix = authoredMatrix;
            _inversePointMatrix = authoredMatrix.inverse;
            _rotation = rotation;
            _restRotation = restRotation;
            _sourcePoint = sourcePoint;
            _sourceRotation = sourceRotation;
            _joint = joint;
            _pivot = pivot;
            _reach = reach;
            _weight = weight;
            _legsWeight = legsWeight;
            _scale = scale;
            _leanInput = leanInput;
            _reachMode = reachMode;
        }

        public Vector3 PointOf(Vector3 authored)
        {
            return _authoredMatrix.MultiplyPoint3x4(authored);
        }

        public Vector3 AuthoredPointOf(Vector3 world)
        {
            return _inversePointMatrix.MultiplyPoint3x4(world);
        }

        public Vector3 PointOf(in PosePartSample sample)
        {
            float weight = _weight * sample.PartWeight;
            Vector3 target = PointTargetOf(sample).LimitedPoint;
            target -= TurnOf(sample) * _pivot;
            Vector3 point = Vector3.Lerp(_sourcePoint, target, weight);

            if (_reachMode == PoseReachMode.AfterBlend)
                point = (Vector3)_footReach.WithinJointReach(point, _joint, _reach);

            Vector3 result = point
                + (Vector3)sample.WorldPointAddition * (_scale * weight)
                + (Vector3)sample.WorldLegsAddition * (_scale * _legsWeight * sample.PartWeight);

            // Blending with the lower pose and cycle additions can push a foot past the leg while the hips turn.
            return _keepsResultWithinReach ? (Vector3)_footReach.WithinJointReach(result, _joint, _reach) : result;
        }

        public Quaternion RotationOf(in PosePartSample sample)
        {
            return Quaternion.Slerp(_sourceRotation, TurnOf(sample) * _restRotation, _weight * sample.PartWeight);
        }

        public PosePointTarget PointTargetOf(in PosePartSample sample)
        {
            float share = sample.PointShare;
            Vector3 requested = Vector3.Lerp(_fromOrigin, _toOrigin, share) + _pointMatrix.MultiplyVector(sample.Point);

            if (_hasFromContact == false && _fromFallback == PosePointFallback.PoseBeneath)
            {
                requested += (_sourcePoint - _fromOrigin) * (1f - share)
                    - _pointMatrix.MultiplyVector(sample.FromPointContribution);
            }

            Vector3 surface = share < 0.5f ? _fromSurface : _toSurface;
            Vector3 limited = requested;

            if (_reachMode == PoseReachMode.Target)
                limited = (Vector3)_footReach.WithinJointReach(requested, _joint, _reach);
            else if (_reachMode == PoseReachMode.SurfaceTarget)
                limited = (Vector3)_wallLimbReach.OnWallWithinReach(requested, _joint, _reach, surface);

            return new PosePointTarget(requested, limited, surface, _joint, _reach);
        }

        public Quaternion TurnOf(in PosePartSample sample)
        {
            float inputShare = sample.Geometry.LeanInputShare;
            Quaternion lean = Quaternion.AngleAxis(sample.LeanDegrees + _leanInput * inputShare, Vector3.right);
            Quaternion twist = Quaternion.AngleAxis(sample.TwistDegrees, Vector3.up);
            Quaternion roll = Quaternion.AngleAxis(sample.RollDegrees, Vector3.forward);

            return _rotation * twist * lean * roll;
        }
    }
}
