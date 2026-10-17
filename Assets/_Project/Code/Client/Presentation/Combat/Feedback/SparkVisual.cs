using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    /// <summary>Вспышка искр: из чего собрана и как живёт на экране. Числа подбираются глазами.</summary>
    [Serializable]
    public sealed class SparkVisual
    {
        [Tooltip("How many cubes the flash is built from.")]
        [Range(1, 48)] [SerializeField] private int _count = 12;

        [Tooltip("Size of one cube in meters.")]
        [Min(0.005f)] [SerializeField] private float _cubeSize = 0.06f;

        [Tooltip("Colour of the sparks. Alpha below one lets the world through.")]
        [SerializeField] private Color _color = new Color(1f, 0.85f, 0.25f, 1f);

        [Tooltip("Slowest spark, in meters per second.")]
        [Min(0f)] [SerializeField] private float _minSpeed = 2f;

        [Tooltip("Fastest spark, in meters per second.")]
        [Min(0f)] [SerializeField] private float _maxSpeed = 5f;

        [Tooltip("How fast the sparks fall, in meters per second squared.")]
        [Min(0f)] [SerializeField] private float _gravity = 9f;

        [Tooltip("How long the flash lives, in seconds.")]
        [Min(0.05f)] [SerializeField] private float _lifetimeSeconds = 0.4f;

        public int Count => _count;
        public float CubeSize => _cubeSize;
        public Color Color => _color;
        public float MinSpeed => _minSpeed;
        public float MaxSpeed => _maxSpeed;
        public float Gravity => _gravity;
        public float LifetimeSeconds => _lifetimeSeconds;

        public static SparkVisual Create(int count, float cubeSize)
        {
            return new SparkVisual { _count = count, _cubeSize = cubeSize };
        }

        public SparkVisual WithSpeed(float min, float max)
        {
            _minSpeed = min;
            _maxSpeed = max;

            return this;
        }

        public SparkVisual WithGravity(float gravity)
        {
            _gravity = gravity;

            return this;
        }

        public SparkVisual WithLifetimeSeconds(float seconds)
        {
            _lifetimeSeconds = seconds;

            return this;
        }
    }
}
