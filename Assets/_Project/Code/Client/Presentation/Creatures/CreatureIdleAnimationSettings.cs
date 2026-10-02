using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Спокойная поза живого существа: дыхание, перенос веса, взгляд и хвост поверх обычной позы.</summary>
    [Serializable]
    public sealed class CreatureIdleAnimationSettings
    {
        [Tooltip("Enable breathing, weight shifts and slow head and tail motion while standing. Other species keep their existing pose until enabled.")]
        [SerializeField] private bool _isEnabled;

        [Tooltip("Speed at which idle motion is fully hidden, in meters per second.")]
        [Min(0.01f)]
        [SerializeField] private float _fadeOutSpeed = 0.7f;

        [Tooltip("Time to enter the standing pose, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float _fadeInSeconds = 0.45f;

        [Tooltip("Time to hide idle motion on movement, attack or stagger, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float _fadeOutSeconds = 0.16f;

        [Tooltip("How far the body rises with a breath, in meters. Uses the mouth breathing period of this species.")]
        [Min(0f)]
        [SerializeField] private float _breathHeight = 0.02f;

        [Tooltip("How far the chest lifts with a breath, in degrees.")]
        [Range(0f, 10f)]
        [SerializeField] private float _chestBreathDegrees = 1.2f;

        [Tooltip("Sideways weight shift, in meters. Planted feet keep their world positions.")]
        [Min(0f)]
        [SerializeField] private float _weightShiftDistance = 0.035f;

        [Tooltip("Small body roll during the weight shift, in degrees.")]
        [Range(0f, 10f)]
        [SerializeField] private float _weightShiftRollDegrees = 1.5f;

        [Tooltip("Length of a slow weight shift cycle, in seconds.")]
        [Min(0.1f)]
        [SerializeField] private float _weightShiftSeconds = 5.5f;

        [Tooltip("How far the head slowly looks to either side, in degrees.")]
        [Range(0f, 30f)]
        [SerializeField] private float _headYawDegrees = 7f;

        [Tooltip("Small head nod while standing, in degrees.")]
        [Range(0f, 10f)]
        [SerializeField] private float _headPitchDegrees = 1.5f;

        [Tooltip("Length of the slow head look cycle, in seconds.")]
        [Min(0.1f)]
        [SerializeField] private float _headLookSeconds = 8f;

        [Tooltip("How far the relaxed tail swings to either side, in degrees.")]
        [Range(0f, 30f)]
        [SerializeField] private float _tailYawDegrees = 6f;

        [Tooltip("Length of the relaxed tail cycle, in seconds.")]
        [Min(0.1f)]
        [SerializeField] private float _tailSwingSeconds = 3.8f;

        public bool IsEnabled => _isEnabled;
        public float FadeOutSpeed => _fadeOutSpeed;
        public float FadeInSeconds => _fadeInSeconds;
        public float FadeOutSeconds => _fadeOutSeconds;
        public float BreathHeight => _breathHeight;
        public float ChestBreathDegrees => _chestBreathDegrees;
        public float WeightShiftDistance => _weightShiftDistance;
        public float WeightShiftRollDegrees => _weightShiftRollDegrees;
        public float WeightShiftSeconds => _weightShiftSeconds;
        public float HeadYawDegrees => _headYawDegrees;
        public float HeadPitchDegrees => _headPitchDegrees;
        public float HeadLookSeconds => _headLookSeconds;
        public float TailYawDegrees => _tailYawDegrees;
        public float TailSwingSeconds => _tailSwingSeconds;
    }
}
