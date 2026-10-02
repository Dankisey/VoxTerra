using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Сложенные крылья, небольшой завал в падении и низкая поза ошеломлённого крылатого.</summary>
    [Serializable]
    public sealed class FlyingCreatureStaggerSettings
    {
        [Tooltip("Nose-down tilt while falling without lift, in degrees.")]
        [Range(0f, 40f)] [SerializeField] private float _fallPitchDegrees = 18f;
        [Tooltip("Sideways tilt while falling, in degrees.")]
        [Range(0f, 40f)] [SerializeField] private float _fallRollDegrees = 16f;
        [Tooltip("Sideways tilt while resting on the ground, in degrees.")]
        [Range(0f, 40f)] [SerializeField] private float _groundRollDegrees = 6f;
        [Tooltip("Hip height as a share of its rest height. Body parts are kept above the ground.")]
        [Range(0.1f, 1f)] [SerializeField] private float _groundHeightShare = 0.45f;
        [Tooltip("Distance from the center to each wing wrist planted on the ground, in meters.")]
        [Range(0.2f, 0.8f)] [SerializeField] private float _groundWristHalfSpan = 0.58f;
        [Tooltip("Small rocking angle while lying on the ground.")]
        [Range(0f, 10f)] [SerializeField] private float _groundRockDegrees = 2f;
        [Tooltip("Length of the slow grounded rocking cycle, in seconds.")]
        [Min(0.1f)] [SerializeField] private float _groundRockSeconds = 1.8f;
        [Tooltip("How long the falling pose takes to replace ordinary flight, in seconds.")]
        [Min(0.01f)] [SerializeField] private float _fadeInSeconds = 0.15f;
        [Tooltip("How long the body takes to return to ordinary flight, in seconds.")]
        [Min(0.01f)] [SerializeField] private float _fadeOutSeconds = 0.3f;
        [Tooltip("How long landing takes to settle into the low pose, in seconds.")]
        [Min(0.01f)] [SerializeField] private float _groundSettleSeconds = 0.18f;

        public float FallPitchDegrees => _fallPitchDegrees;
        public float FallRollDegrees => _fallRollDegrees;
        public float GroundRollDegrees => _groundRollDegrees;
        public float GroundHeightShare => _groundHeightShare;
        public float GroundWristHalfSpan => _groundWristHalfSpan;
        public float GroundRockDegrees => _groundRockDegrees;
        public float GroundRockSeconds => _groundRockSeconds;
        public float FadeInSeconds => _fadeInSeconds;
        public float FadeOutSeconds => _fadeOutSeconds;
        public float GroundSettleSeconds => _groundSettleSeconds;
    }
}