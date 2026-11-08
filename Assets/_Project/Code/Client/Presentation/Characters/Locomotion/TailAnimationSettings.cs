using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    [Serializable]
    public sealed class TailAnimationSettings
    {
        [Tooltip("Resting pitch of the tail root in body axes, in degrees. Negative points it down. Motion lifts and swings it from here.")]
        [Range(-90f, 90f)]
        [SerializeField] private float _restPitchDegrees;

        [Tooltip("Resting pitch of the middle tail section relative to the root, in degrees. Negative bends it down.")]
        [Range(-90f, 90f)]
        [SerializeField] private float _middleRestPitchDegrees;

        [Tooltip("Resting pitch of the tip section relative to the middle, in degrees. Positive bends it up.")]
        [Range(-90f, 90f)]
        [SerializeField] private float _tipRestPitchDegrees;

        [Tooltip("Extra upward tail rotation at full stagger seating, in degrees. Blends with the seated pose.")]
        [Range(0f, 150f)]
        [SerializeField] private float _seatedLiftDegrees = 110f;

        [Tooltip("Upward angle of a seated tail chain extending behind the body.")]
        [Range(0f, 45f)]
        [SerializeField] private float _chainSeatedPitchDegrees = 10f;

        [Tooltip("How far the tail root slides up the torso while sitting, in meters at normal body size.")]
        [Min(0f)]
        [SerializeField] private float _chainSeatedRootSlide = 0.125f;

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

        [Tooltip("How far the relaxed tail swings to either side while standing, in degrees. It fades out with speed.")]
        [Range(0f, 30f)]
        [SerializeField] private float _idleSwayDegrees = 6f;

        [Tooltip("Length of the relaxed tail swing cycle, in seconds.")]
        [Min(0.1f)]
        [SerializeField] private float _idleSwaySeconds = 3.8f;

        [Tooltip("Additional turn of the middle tail section, as a share of the root turn.")]
        [Range(0f, 1f)]
        [SerializeField] private float _middleTurnShare = 0.3f;

        [Tooltip("Additional turn of the tip section, as a share of the root turn.")]
        [Range(0f, 1f)]
        [SerializeField] private float _tipTurnShare = 0.2f;

        [Tooltip("How quickly the middle tail section follows the root, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float _middleTimeConstant = 0.12f;

        [Tooltip("How quickly the tip section follows the root, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float _tipTimeConstant = 0.24f;

        public float RestPitchDegrees => _restPitchDegrees;
        public float MiddleRestPitchDegrees => _middleRestPitchDegrees;
        public float TipRestPitchDegrees => _tipRestPitchDegrees;
        public float RunLiftDegrees => _runLiftDegrees;
        public float SeatedLiftDegrees => _seatedLiftDegrees;
        public float ChainSeatedPitchDegrees => _chainSeatedPitchDegrees;
        public float ChainSeatedRootSlide => _chainSeatedRootSlide;
        public float FullLiftSpeed => _fullLiftSpeed;
        public float TurnSwingDegrees => _turnSwingDegrees;
        public float FullSwingTurnSpeed => _fullSwingTurnSpeed;
        public float StrideBobDegrees => _strideBobDegrees;
        public float TimeConstant => _timeConstant;
        public float IdleSwayDegrees => _idleSwayDegrees;
        public float IdleSwaySeconds => _idleSwaySeconds;
        public float MiddleTurnShare => _middleTurnShare;
        public float TipTurnShare => _tipTurnShare;
        public float MiddleTimeConstant => _middleTimeConstant;
        public float TipTimeConstant => _tipTimeConstant;
    }
}
