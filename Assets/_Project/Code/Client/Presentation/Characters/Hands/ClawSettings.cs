using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Hands
{
    [Serializable]
    public sealed class ClawSettings
    {
        [Tooltip("Claw size while the body does nothing, as a share of the full size.")]
        [SerializeField, Range(0f, 1f)] private float _restSize = 0.4f;

        [Tooltip("Time for the claws to grow to full size when an action starts, in seconds. Short, so the claws are out before the strike lands.")]
        [SerializeField, Min(0.01f)] private float _drawSeconds = 0.08f;

        [Tooltip("Time the claws stay out after the last action ends, in seconds. Covers the pause between strikes of a combo.")]
        [SerializeField, Min(0f)] private float _holdSeconds = 1.5f;

        [Tooltip("Time for the claws to shrink back to the rest size after the hold, in seconds.")]
        [SerializeField, Min(0.01f)] private float _sheathSeconds = 0.2f;

        public float RestSize => _restSize;

        public float DrawSeconds => _drawSeconds;

        public float HoldSeconds => _holdSeconds;

        public float SheathSeconds => _sheathSeconds;
    }
}
