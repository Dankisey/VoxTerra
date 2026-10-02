using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Как ходит хвост: поднимается на бегу, отстаёт на развороте и покачивается в такт шагу.</summary>
    /// <remarks>Читает только существо с костью хвоста. Хвост не физичный: в тело он может заходить, решение пользователя 2026-10-02.</remarks>
    [Serializable]
    public sealed class TailAnimationSettings
    {
        [Tooltip("How far the tail lifts at a full run, in degrees. A running wolf carries its tail almost level with the back.")]
        [Range(0f, 60f)]
        [SerializeField] private float _runLiftDegrees = 25f;

        [Tooltip("Speed at which the tail is lifted the full amount, in m/s.")]
        [Min(0.1f)]
        [SerializeField] private float _fullLiftSpeed = 5f;

        [Tooltip("How far the tail swings to the side while the body turns, in degrees. It lags behind the turn.")]
        [Range(0f, 60f)]
        [SerializeField] private float _turnSwingDegrees = 20f;

        [Tooltip("Turn speed at which the tail swings the full amount, in degrees per second.")]
        [Min(1f)]
        [SerializeField] private float _fullSwingTurnSpeed = 180f;

        [Tooltip("How far the tail bobs up and down once per stride at a full run, in degrees.")]
        [Range(0f, 30f)]
        [SerializeField] private float _strideBobDegrees = 6f;

        [Tooltip("How quickly the tail follows, in seconds. Larger lags more and reads heavier.")]
        [Min(0.01f)]
        [SerializeField] private float _timeConstant = 0.15f;

        public float RunLiftDegrees => _runLiftDegrees;
        public float FullLiftSpeed => _fullLiftSpeed;
        public float TurnSwingDegrees => _turnSwingDegrees;
        public float FullSwingTurnSpeed => _fullSwingTurnSpeed;
        public float StrideBobDegrees => _strideBobDegrees;
        public float TimeConstant => _timeConstant;
    }
}
