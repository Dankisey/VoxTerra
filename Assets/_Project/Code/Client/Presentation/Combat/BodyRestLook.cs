using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Как снаряд сидит в теле: случайное место в зоне со стороны выстрела, наклон, поворот и глубина.</summary>
    /// <remarks>
    /// Только косметика, как стрелы в Minecraft: серверная точка попадания и урон не меняются. Место выбирается
    /// в коробке зоны (<c>BodyHitbox</c>) на той её половине, откуда прилетел снаряд, хвост смотрит наружу
    /// примерно к стрелку. Глубина отсчитывается от входа в сам меш зоны (<see cref="BodyRestFitter"/>),
    /// без меша — от грани коробки. Случайность — <c>SeededFraction</c> от стрелка и номера снаряда:
    /// все зрители выбирают одно, а досадка в меш следует позе тела у каждого зрителя.
    /// </remarks>
    [Serializable]
    public sealed class BodyRestLook
    {
        private const float DEFAULT_SPOT_SHARE = 0.8f;
        private const float DEFAULT_MIN_DEPTH = 0.16f;
        private const float DEFAULT_MAX_DEPTH = 0.3f;
        private const float DEFAULT_OUTWARD_SHARE = 0.45f;
        private const float DEFAULT_MAX_ROLL_DEGREES = 360f;
        private const float DEFAULT_TIP_INSET = 0.05f;
        private const float DEFAULT_MODEL_MARGIN = 0.15f;

        [Tooltip("How far from the middle of the hit box the spot may lie, as a share of its half size. One reaches the faces.")]
        [Range(0f, 1f)] [SerializeField] private float _spotShare = DEFAULT_SPOT_SHARE;

        [Tooltip("Smallest depth the tip sinks past the surface of the model along the shaft, in meters. Without a model it is counted from the surface of the hit box.")]
        [Min(0f)] [SerializeField] private float _minDepth = DEFAULT_MIN_DEPTH;

        [Tooltip("Largest depth the tip sinks past the surface of the model along the shaft, in meters. A thin body makes it shorter, so the tip never comes out the other side.")]
        [Min(0f)] [SerializeField] private float _maxDepth = DEFAULT_MAX_DEPTH;

        [Tooltip("How much the shaft turns from the flight direction toward pointing straight out of the body. Zero keeps the flight direction, one points the tail straight out from the middle of the box.")]
        [Range(0f, 1f)] [SerializeField] private float _outwardShare = DEFAULT_OUTWARD_SHARE;

        [Tooltip("Largest turn of the projectile around its own shaft, in degrees.")]
        [Range(0f, 360f)] [SerializeField] private float _maxRollDegrees = DEFAULT_MAX_ROLL_DEGREES;

        [Tooltip("How far the tip stays before the point where the shaft leaves the model, in meters. Without a model it stays this far inside every face of the hit box.")]
        [Min(0f)] [SerializeField] private float _tipInset = DEFAULT_TIP_INSET;

        [Tooltip("How far outside the hit box the shaft may still enter the model, in meters. Covers a turned or leaning body; parts further away, like a tail membrane, do not take the projectile.")]
        [Min(0f)] [SerializeField] private float _modelMargin = DEFAULT_MODEL_MARGIN;

        public float SpotShare => _spotShare;
        public float MinDepth => Mathf.Min(_minDepth, _maxDepth);
        public float MaxDepth => Mathf.Max(_minDepth, _maxDepth);
        public float OutwardShare => _outwardShare;
        public float MaxRollDegrees => _maxRollDegrees;
        public float TipInset => _tipInset;
        public float ModelMargin => _modelMargin;
    }
}
