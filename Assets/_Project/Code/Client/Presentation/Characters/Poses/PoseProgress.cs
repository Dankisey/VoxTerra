using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    [Serializable]
    public sealed class PoseProgress
    {
        internal const string SOURCE_FIELD = nameof(_source);
        internal const string START_FIELD = nameof(_start);
        internal const string END_FIELD = nameof(_end);
        internal const string CURVE_FIELD = nameof(_curve);

        [SerializeField] private PoseProgressSource _source;
        [SerializeField] private float _start;
        [SerializeField] private float _end = 1f;
        [SerializeField] private PoseProgressCurve _curve;

        public PoseProgress()
        {
        }

        public PoseProgress(PoseProgressSource source)
        {
            _source = source;
        }

        public PoseProgressSource Source => _source;
        public float Start => _start;
        public float End => _end;
        public PoseProgressCurve Curve => _curve;

        public PoseProgress WithRange(float start, float end)
        {
            _start = start;
            _end = end;

            return this;
        }

        public PoseProgress WithCurve(PoseProgressCurve curve)
        {
            _curve = curve;

            return this;
        }
    }

    public enum PoseProgressSource { Phase = 0, Main = 1, Secondary = 2 }
    public enum PoseProgressCurve { Phase = 0, Linear = 1, SmoothStep = 2 }
}
