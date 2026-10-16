using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Stagger
{
    /// <summary>Небольшое покачивание головы ошеломлённого бойца поверх его обычной позы.</summary>
    [Serializable]
    public sealed class StaggerHeadSettings
    {
        [Tooltip("Front-to-back radius of the circular head motion, in degrees.")]
        [SerializeField, Range(0f, 15f)] private float _pitchDegrees = 7f;

        [Tooltip("Side-to-side radius of the circular head motion, in degrees.")]
        [SerializeField, Range(0f, 20f)] private float _rollDegrees = 7f;

        [Tooltip("Length of one full circular head motion, in seconds.")]
        [SerializeField, Min(0.1f)] private float _cycleSeconds = 1.2f;

        [Tooltip("How long the head sway takes to reach full weight, in seconds.")]
        [SerializeField, Min(0.01f)] private float _fadeInSeconds = 0.12f;

        [Tooltip("How long the head sway takes to return to the normal pose, in seconds.")]
        [SerializeField, Min(0.01f)] private float _fadeOutSeconds = 0.2f;

        public float PitchDegrees => _pitchDegrees;
        public float RollDegrees => _rollDegrees;
        public float CycleSeconds => _cycleSeconds;
        public float FadeInSeconds => _fadeInSeconds;
        public float FadeOutSeconds => _fadeOutSeconds;
    }
}
