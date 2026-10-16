using System;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Stagger
{
    /// <summary>Посадка ошеломлённого персонажа: сама поза — дорожка, здесь — как быстро в неё садятся и встают.</summary>
    [Serializable]
    public sealed class CharacterStaggerPoseSettings
    {
        /// <summary>Посадка неподвижна, поэтому у дорожки одна фаза, и она всегда пройдена целиком.</summary>
        public const int SEAT_PHASE = 0;

        public const float SEAT_PHASE_SHARE = 1f;

        [Tooltip("Seated pose: low hips, torso leaning back, hands on the ground behind the body, feet stretched forward.")]
        [SerializeField] private PoseTrack _seat;

        [Tooltip("Time to sit down after a grounded stagger starts, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float _sitDownSeconds = 0.18f;

        [Tooltip("Time to return to the ordinary pose after stagger ends, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float _standUpSeconds = 0.24f;

        public PoseTrack Seat => _seat;
        public float SitDownSeconds => _sitDownSeconds;
        public float StandUpSeconds => _standUpSeconds;
    }
}
