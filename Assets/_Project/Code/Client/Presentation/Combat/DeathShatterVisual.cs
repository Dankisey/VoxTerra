using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Рассыпание тела на кубики при смерти: размер и число кубиков, разлёт, отскок и угасание.</summary>
    /// <remarks>Числа подбираются глазами; в симуляцию и хэш боевого контента они не входят.</remarks>
    [Serializable]
    public sealed class DeathShatterVisual
    {
        private const float MIN_CUBE_SIZE = 0.01f;
        private const int MIN_CUBES = 1;
        private const int MAX_CUBES = 400;

        [Tooltip("Size of one cube in meters.")]
        [Min(MIN_CUBE_SIZE)] [SerializeField] private float _cubeSize = 0.1f;

        [Tooltip("How many cubes one square meter of the visible body surface turns into.")]
        [Min(0f)] [SerializeField] private float _cubesPerSquareMeter = 40f;

        [Tooltip("Upper limit of cubes from one body, whatever its size.")]
        [Range(MIN_CUBES, MAX_CUBES)] [SerializeField] private int _maxCubes = 180;

        [Tooltip("Slowest sideways speed away from the middle of the body, in meters per second.")]
        [Min(0f)] [SerializeField] private float _minOutwardSpeed = 0.6f;

        [Tooltip("Fastest sideways speed away from the middle of the body, in meters per second.")]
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
        [Min(0.1f)] [SerializeField] private float _lifetimeSeconds = 2f;

        [Tooltip("Up to this many seconds some cubes vanish earlier, so they do not all go at once.")]
        [Min(0f)] [SerializeField] private float _lifetimeSpreadSeconds = 0.5f;

        [Tooltip("Last seconds of its life a cube spends shrinking to nothing.")]
        [Min(0.01f)] [SerializeField] private float _shrinkSeconds = 0.6f;

        public float CubeSize => Mathf.Max(_cubeSize, MIN_CUBE_SIZE);
        public float CubesPerSquareMeter => _cubesPerSquareMeter;
        public int MaxCubes => Mathf.Clamp(_maxCubes, MIN_CUBES, MAX_CUBES);
        public float MinOutwardSpeed => _minOutwardSpeed;
        public float MaxOutwardSpeed => _maxOutwardSpeed;
        public float MinUpSpeed => _minUpSpeed;
        public float MaxUpSpeed => _maxUpSpeed;
        public float Gravity => _gravity;
        public float Bounce => _bounce;
        public float RestSpeed => _restSpeed;
        public float ImpactFriction => _impactFriction;
        public float SlideFriction => _slideFriction;
        public float LifetimeSeconds => _lifetimeSeconds;
        public float LifetimeSpreadSeconds => _lifetimeSpreadSeconds;
        public float ShrinkSeconds => _shrinkSeconds;
    }
}
