using _Project.Code.Client.Presentation.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Снимок якоря части: перевод ключа, веса, досягаемость и пивот считаются тем же способом в игре и редакторе.</summary>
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
            PoseReachMode reachMode
        )
        {
            _pointMatrix = pointMatrix;
            _inversePointMatrix = pointMatrix.inverse;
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
            return _pointMatrix.MultiplyPoint3x4(authored);
        }

        public Vector3 AuthoredPointOf(Vector3 world)
        {
            return _inversePointMatrix.MultiplyPoint3x4(world);
        }

        public Vector3 PointOf(in PosePartSample sample)
        {
            float weight = _weight * sample.PartWeight;
            Vector3 target = PointOf(sample.Point);

            if (_reachMode == PoseReachMode.Target)
                target = (Vector3)FootStepper.WithinJointReach(target, _joint, _reach);

            target -= TurnOf(sample) * _pivot;
            Vector3 point = Vector3.Lerp(_sourcePoint, target, weight);

            if (_reachMode == PoseReachMode.AfterBlend)
                point = (Vector3)FootStepper.WithinJointReach(point, _joint, _reach);

            return point
                + (Vector3)sample.WorldPointAddition * (_scale * weight)
                + (Vector3)sample.WorldLegsAddition * (_scale * _legsWeight * sample.PartWeight);
        }

        public Quaternion RotationOf(in PosePartSample sample)
        {
            return Quaternion.Slerp(_sourceRotation, TurnOf(sample) * _restRotation, _weight * sample.PartWeight);
        }

        public Quaternion TurnOf(in PosePartSample sample)
        {
            float inputShare = sample.Geometry.LeanInputShare;
            Quaternion lean = Quaternion.AngleAxis(sample.LeanDegrees + _leanInput * inputShare, Vector3.right);
            Quaternion twist = Quaternion.AngleAxis(sample.TwistDegrees, Vector3.up);

            return _rotation * twist * lean;
        }
    }
}
