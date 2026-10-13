using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Откуда часть берёт ход между ключами и как проходит выбранный участок.</summary>
    [Serializable]
    public sealed class PoseProgress
    {
        [SerializeField] private PoseProgressSource _source;
        [SerializeField] private float _start;
        [SerializeField] private float _end = 1f;
        [SerializeField] private PoseProgressCurve _curve;

        public PoseProgressSource Source => _source;
        public float Start => _start;
        public float End => _end;
        public PoseProgressCurve Curve => _curve;

        public static PoseProgress From(PoseProgressSource source)
        {
            return new PoseProgress { _source = source };
        }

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
