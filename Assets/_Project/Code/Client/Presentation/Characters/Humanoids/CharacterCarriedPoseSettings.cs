using System;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    /// <summary>Часы, переходы и повороты тела в чужой руке и в полёте броска. Конечности — в дорожке.</summary>
    /// <remarks>Дорожка — две циклические фазы: вис и кувырок. Высоты — в обычном росте, арматура уменьшает их сама.</remarks>
    [Serializable]
    public sealed class CharacterCarriedPoseSettings
    {
        public const int HANG_PHASE = 0;
        public const int TUMBLE_PHASE = 1;

        [SerializeField] private PoseTrack _track;

        [Header("Fade")]
        [Tooltip("Time to blend into the pose once grabbed, in seconds. Short: the grab is a yank.")]
        [SerializeField, Min(0.01f)] private float _enterSeconds = 0.1f;

        [Tooltip("Time to blend back to the ordinary pose after landing or being dropped, in seconds.")]
        [SerializeField, Min(0.01f)] private float _exitSeconds = 0.25f;

        [Tooltip("Time to switch from hanging to tumbling once thrown, in seconds.")]
        [SerializeField, Min(0.01f)] private float _tumbleBlendSeconds = 0.1f;

        [Header("Motion")]
        [Tooltip("Time of one kick of the flailing arms and legs, in seconds.")]
        [SerializeField, Min(0.05f)] private float _flailSeconds = 0.45f;

        [Tooltip("Height of the scruff the body hangs from, in meters above the feet at ordinary size.")]
        [SerializeField, Min(0f)] private float _hangPivotHeight = 1.45f;

        [Tooltip("How far ahead of the holding hand the body hangs, along the holder's forward, in meters at ordinary size: the fist holds the scruff and leaves the face open.")]
        [SerializeField, Min(0f)] private float _hangAhead = 0.35f;

        [Tooltip("Time the shown body takes to leave the holding hand for its own place once thrown or dropped, in seconds.")]
        [SerializeField, Min(0.01f)] private float _handReleaseSeconds = 0.1f;

        [Tooltip("How far the hanging body swings forward and back from its scruff, in degrees.")]
        [SerializeField, Min(0f)] private float _hangSwingDegrees = 12f;

        [Tooltip("Height of the middle the thrown body tumbles around, in meters above the feet at ordinary size.")]
        [SerializeField, Min(0f)] private float _tumblePivotHeight = 1f;

        [Tooltip("How fast the thrown body tumbles head over heels, in degrees per second.")]
        [SerializeField, Min(0f)] private float _tumbleDegreesPerSecond = 720f;

        public PoseTrack Track => _track;
        public float EnterSeconds => _enterSeconds;
        public float ExitSeconds => _exitSeconds;
        public float TumbleBlendSeconds => _tumbleBlendSeconds;
        public float FlailSeconds => _flailSeconds;
        public float HangPivotHeight => _hangPivotHeight;
        public float HangAhead => _hangAhead;
        public float HandReleaseSeconds => _handReleaseSeconds;
        public float HangSwingDegrees => _hangSwingDegrees;
        public float TumblePivotHeight => _tumblePivotHeight;
        public float TumbleDegreesPerSecond => _tumbleDegreesPerSecond;

        public void WithTrackForAuthoring(PoseTrack track)
        {
            _track = track;
        }
    }
}
