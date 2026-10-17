using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Scatter
{
    /// <summary>Как летят и гаснут кубики разлёта вокселей: скорость от середины, падение, отскок, скольжение и срок.</summary>
    [Serializable]
    public sealed class VoxelScatterMotion
    {
        private const float MIN_LIFETIME_SECONDS = 0.1f;
        private const float MIN_SHRINK_SECONDS = 0.01f;

        [Tooltip("Slowest sideways speed away from the middle of the scatter, in meters per second.")]
        [Min(0f)] [SerializeField] private float _minOutwardSpeed = 0.6f;

        [Tooltip("Fastest sideways speed away from the middle of the scatter, in meters per second.")]
        [Min(0f)] [SerializeField] private float _maxOutwardSpeed = 2.4f;

        [Tooltip("Slowest upward speed at the start, in meters per second.")]
        [Min(0f)] [SerializeField] private float _minUpSpeed = 1.2f;

        [Tooltip("Fastest upward speed at the start, in meters per second.")]
        [Min(0f)] [SerializeField] private float _maxUpSpeed = 4f;

        [Tooltip("How fast the cubes fall, in meters per second squared.")]
        [Min(0f)] [SerializeField] private float _gravity = 16f;

        [Tooltip("Share of the speed a cube keeps when it bounces off a block.")]
        [Range(0f, 1f)] [SerializeField] private float _bounce = 0.35f;

        [Tooltip("A cube that hits the ground slower than this, in meters per second, stops bouncing and lies there.")]
        [Min(0f)] [SerializeField] private float _restSpeed = 1.2f;

        [Tooltip("Share of the sideways speed a cube keeps after each hit of the ground.")]
        [Range(0f, 1f)] [SerializeField] private float _impactFriction = 0.6f;

        [Tooltip("How quickly a cube lying on the ground stops sliding, per second.")]
        [Min(0f)] [SerializeField] private float _slideFriction = 5f;

        [Tooltip("How long the longest-living cube stays, in seconds.")]
        [Min(MIN_LIFETIME_SECONDS)] [SerializeField] private float _lifetimeSeconds = 2f;

        [Tooltip("Up to this many seconds some cubes vanish earlier, so they do not all go at once.")]
        [Min(0f)] [SerializeField] private float _lifetimeSpreadSeconds = 0.5f;

        [Tooltip("Last seconds of its life a cube spends shrinking to nothing.")]
        [Min(MIN_SHRINK_SECONDS)] [SerializeField] private float _shrinkSeconds = 0.6f;

        public float MinOutwardSpeed => _minOutwardSpeed;
        public float MaxOutwardSpeed => _maxOutwardSpeed;
        public float MinUpSpeed => _minUpSpeed;
        public float MaxUpSpeed => _maxUpSpeed;
        public float Gravity => _gravity;
        public float Bounce => _bounce;
        public float RestSpeed => _restSpeed;
        public float ImpactFriction => _impactFriction;
        public float SlideFriction => _slideFriction;
        public float LifetimeSeconds => Mathf.Max(_lifetimeSeconds, MIN_LIFETIME_SECONDS);
        public float LifetimeSpreadSeconds => _lifetimeSpreadSeconds;
        public float ShrinkSeconds => Mathf.Max(_shrinkSeconds, MIN_SHRINK_SECONDS);

        public VoxelScatterMotion WithOutwardSpeed(float min, float max)
        {
            _minOutwardSpeed = min;
            _maxOutwardSpeed = max;

            return this;
        }

        public VoxelScatterMotion WithUpSpeed(float min, float max)
        {
            _minUpSpeed = min;
            _maxUpSpeed = max;

            return this;
        }

        public VoxelScatterMotion WithLifetimeSeconds(float seconds, float spreadSeconds)
        {
            _lifetimeSeconds = seconds;
            _lifetimeSpreadSeconds = spreadSeconds;

            return this;
        }
    }
}
