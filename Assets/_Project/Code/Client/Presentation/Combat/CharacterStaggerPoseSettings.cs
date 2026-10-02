using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Сидячая поза ошеломлённого персонажа: низкий таз, опора руками сзади и вытянутые стопы.</summary>
    [Serializable]
    public sealed class CharacterStaggerPoseSettings
    {
        [Tooltip("Time to sit down after a grounded stagger starts, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float _sitDownSeconds = 0.18f;

        [Tooltip("Time to return to the ordinary pose after stagger ends, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float _standUpSeconds = 0.24f;

        [Tooltip("Hip height above the feet origin while seated, in meters at the natural character scale.")]
        [Min(0f)]
        [SerializeField] private float _seatHeight = 0.09375f;

        [Tooltip("Small backward shift of the hips while seated, in meters.")]
        [Min(0f)]
        [SerializeField] private float _seatBack = 0.05f;

        [Tooltip("Small backwards lean while seated. Keep the torso clearly more upright than horizontal.")]
        [Range(0f, 80f)]
        [SerializeField] private float _backLeanDegrees = 32f;

        [Tooltip("Torso height while seated. A small crouch lets short arms support the body without a deep recline.")]
        [Range(0.5f, 1f)]
        [SerializeField] private float _torsoHeightShare = 0.82f;

        [Tooltip("Hand bone height above the ground. The centered hand cube rests with its lower face on the ground.")]
        [Min(0f)]
        [SerializeField] private float _handHeight = 0.125f;

        [Tooltip("Hand positions to either side of the body, in meters.")]
        [Min(0f)]
        [SerializeField] private float _handSide = 0.28f;

        [Tooltip("How far behind the feet origin the hands support the body, in meters.")]
        [Min(0f)]
        [SerializeField] private float _handBack = 0.36f;

        [Tooltip("How far forward the feet extend while seated, in meters.")]
        [Min(0f)]
        [SerializeField] private float _footForward = 0.55f;

        public float SitDownSeconds => _sitDownSeconds;
        public float StandUpSeconds => _standUpSeconds;
        public float SeatHeight => _seatHeight;
        public float SeatBack => _seatBack;
        public float BackLeanDegrees => _backLeanDegrees;
        public float TorsoHeightShare => _torsoHeightShare;
        public float HandHeight => _handHeight;
        public float HandSide => _handSide;
        public float HandBack => _handBack;
        public float FootForward => _footForward;
    }
}
