using System;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    /// <summary>Часы, переходы и реакция плавания на движение. Авторские ключи и циклы лежат в дорожке.</summary>
    [Serializable]
    public sealed class CharacterSwimPoseSettings
    {
        [SerializeField] private PoseTrack _track;

        [Header("Fade")]
        [Tooltip("Time to blend into the swimming pose after the body starts swimming, in seconds.")]
        [SerializeField, Min(0.01f)] private float _enterSeconds = 0.2f;

        [Tooltip("Time to blend back to the ordinary pose after the body stops swimming, in seconds.")]
        [SerializeField, Min(0.01f)] private float _exitSeconds = 0.25f;

        [Tooltip("Time a strike or a bow draw takes to straighten the body and free the arms, and to give them back, in seconds. The legs keep kicking.")]
        [SerializeField, Min(0.01f)] private float _actionBlendSeconds = 0.15f;

        [Header("Motion")]
        [Tooltip("Largest forward lean at the surface, in degrees: the head stays above water. Under water the body follows its motion fully, head first.")]
        [SerializeField, Range(0f, 90f)] private float _surfaceMaxLeanDegrees = 70f;

        [Tooltip("Speed at which the body is fully stretched along its motion, in m/s. Slower blends toward treading.")]
        [SerializeField, Min(0.1f)] private float _fullStrokeSpeed = 2.5f;

        [Tooltip("How fast the lean follows a change of motion, in seconds.")]
        [SerializeField, Min(0.01f)] private float _leanTimeConstant = 0.15f;

        [Tooltip("Height above the feet origin the body turns around when it leans, in meters. A flat body lies at this height: at the surface, not at the feet of its box.")]
        [SerializeField, Min(0f)] private float _bodyPivotHeight = 1.1f;

        [Header("Cycles")]
        [Tooltip("Seconds of one bob up and down.")]
        [SerializeField, Min(0.1f)] private float _bobSeconds = 2.2f;

        [Tooltip("Seconds of one arm stroke cycle at full swimming speed.")]
        [SerializeField, Min(0.1f)] private float _strokeSeconds = 0.9f;

        [Tooltip("Seconds of one paddling cycle while treading water.")]
        [SerializeField, Min(0.1f)] private float _treadSeconds = 1.4f;

        public PoseTrack Track => _track;
        public float EnterSeconds => _enterSeconds;
        public float ExitSeconds => _exitSeconds;
        public float ActionBlendSeconds => _actionBlendSeconds;
        public float SurfaceMaxLeanDegrees => _surfaceMaxLeanDegrees;
        public float FullStrokeSpeed => _fullStrokeSpeed;
        public float LeanTimeConstant => _leanTimeConstant;
        public float BodyPivotHeight => _bodyPivotHeight;
        public float BobSeconds => _bobSeconds;
        public float StrokeSeconds => _strokeSeconds;
        public float TreadSeconds => _treadSeconds;

        public void WithTrackForAuthoring(PoseTrack track)
        {
            _track = track;
        }
    }
}
