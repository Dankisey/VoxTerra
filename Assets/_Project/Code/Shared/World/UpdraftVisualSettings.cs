using System;
using UnityEngine;

namespace _Project.Code.Shared.World
{
    /// <summary>Как видны восходящие потоки: штрихи, летящие вверх внутри столба. Только вид, на симуляцию не влияет.</summary>
    [Serializable]
    public sealed class UpdraftVisualSettings
    {
        [Tooltip("How many random blocks around the camera are checked per second. A streak starts in each one that is an updraft, so a bigger column shows more streaks.")]
        [SerializeField, Min(0)] private int _samplesPerSecond = 5000;

        [Tooltip("How far from the camera along the ground streaks may start, in blocks.")]
        [SerializeField, Min(1)] private int _horizontalRadius = 40;

        [Tooltip("How far above and below the camera streaks may start, in blocks.")]
        [SerializeField, Min(1)] private int _verticalRadius = 24;

        [Tooltip("Speed of a streak up, in m/s. Close to the lift of the glider, so the wind reads as fast as it lifts.")]
        [SerializeField, Min(0f)] private float _riseSpeed = 12f;

        [Tooltip("Life of one streak, in seconds.")]
        [SerializeField, Min(0.05f)] private float _lifetimeSeconds = 1.2f;

        [Tooltip("Width of one streak, in meters.")]
        [SerializeField, Min(0.01f)] private float _size = 0.08f;

        [SerializeField] private Color _color = new Color(1f, 1f, 1f, 0.45f);

        public int SamplesPerSecond => _samplesPerSecond;
        public int HorizontalRadius => _horizontalRadius;
        public int VerticalRadius => _verticalRadius;
        public float RiseSpeed => _riseSpeed;
        public float LifetimeSeconds => _lifetimeSeconds;
        public float Size => _size;
        public Color Color => _color;
    }
}
