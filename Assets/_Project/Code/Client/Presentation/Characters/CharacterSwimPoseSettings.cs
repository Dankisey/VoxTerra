using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Числа позы плавания игрока: наклон корпуса, гребки руками и ногами. Только вид, симуляцию не меняют.</summary>
    [Serializable]
    public sealed class CharacterSwimPoseSettings
    {
        [Header("Fade")]
        [Tooltip("Time to blend into the swimming pose after the body starts swimming, in seconds.")]
        [SerializeField, Min(0.01f)] private float _enterSeconds = 0.2f;

        [Tooltip("Time to blend back to the ordinary pose after the body stops swimming, in seconds.")]
        [SerializeField, Min(0.01f)] private float _exitSeconds = 0.25f;

        [Tooltip("Time a strike or a bow draw takes to straighten the body and free the arms, and to give them back, in seconds. The legs keep kicking.")]
        [SerializeField, Min(0.01f)] private float _actionBlendSeconds = 0.15f;

        [Header("Body")]
        [Tooltip("Forward lean of a swimmer staying in place, in degrees from upright: treading water.")]
        [SerializeField, Range(0f, 60f)] private float _treadLeanDegrees = 12f;

        [Tooltip("Largest forward lean at the surface, in degrees: the head stays above water. Under water the body follows its motion fully, head first.")]
        [SerializeField, Range(0f, 90f)] private float _surfaceMaxLeanDegrees = 70f;

        [Tooltip("Speed at which the body is fully stretched along its motion, in m/s. Slower blends toward treading.")]
        [SerializeField, Min(0.1f)] private float _fullStrokeSpeed = 2.5f;

        [Tooltip("How fast the lean follows a change of motion, in seconds.")]
        [SerializeField, Min(0.01f)] private float _leanTimeConstant = 0.15f;

        [Tooltip("Height above the feet origin the body turns around when it leans, in meters. A flat body lies at this height: at the surface, not at the feet of its box.")]
        [SerializeField, Min(0f)] private float _bodyPivotHeight = 1.1f;

        [Tooltip("Share of the body lean the head turns back, so the face looks ahead instead of down.")]
        [SerializeField, Range(0f, 1f)] private float _headUpShare = 0.6f;

        [Header("Strokes")]
        [Tooltip("Seconds of one arm stroke cycle at full swimming speed.")]
        [SerializeField, Min(0.1f)] private float _strokeSeconds = 0.9f;

        [Tooltip("Seconds of one paddling cycle while treading water.")]
        [SerializeField, Min(0.1f)] private float _treadSeconds = 1.4f;

        [Tooltip("How far ahead of the shoulder the hand reaches at the start of a stroke, along the body, in meters.")]
        [SerializeField, Min(0f)] private float _strokeReach = 0.55f;

        [Tooltip("How deep below the body the hand pulls, in meters.")]
        [SerializeField, Min(0f)] private float _strokeDepth = 0.35f;

        [Tooltip("Hands out to the sides of the body, in meters.")]
        [SerializeField, Min(0f)] private float _handSide = 0.25f;

        [Tooltip("Paddling hands while treading: in front of the chest, sweeping sideways, in meters.")]
        [SerializeField, Min(0f)] private float _treadHandForward = 0.35f;

        [Tooltip("Sideways sweep of the paddling hands, in meters.")]
        [SerializeField, Min(0f)] private float _treadHandSweep = 0.15f;

        [Tooltip("Up and down travel of each foot in a kick, in meters. The legs keep their bent jump pose and kick from it.")]
        [SerializeField, Min(0f)] private float _kickAmplitude = 0.18f;

        [Tooltip("Up and down travel of each foot while treading water, in meters.")]
        [SerializeField, Min(0f)] private float _treadKickAmplitude = 0.1f;

        [Tooltip("Kicks per arm stroke.")]
        [SerializeField, Min(0.5f)] private float _kicksPerStroke = 2f;

        public float EnterSeconds => _enterSeconds;
        public float ExitSeconds => _exitSeconds;
        public float ActionBlendSeconds => _actionBlendSeconds;
        public float TreadLeanDegrees => _treadLeanDegrees;
        public float SurfaceMaxLeanDegrees => _surfaceMaxLeanDegrees;
        public float FullStrokeSpeed => _fullStrokeSpeed;
        public float LeanTimeConstant => _leanTimeConstant;
        public float BodyPivotHeight => _bodyPivotHeight;
        public float HeadUpShare => _headUpShare;
        public float StrokeSeconds => _strokeSeconds;
        public float TreadSeconds => _treadSeconds;
        public float StrokeReach => _strokeReach;
        public float StrokeDepth => _strokeDepth;
        public float HandSide => _handSide;
        public float TreadHandForward => _treadHandForward;
        public float TreadHandSweep => _treadHandSweep;
        public float KickAmplitude => _kickAmplitude;
        public float TreadKickAmplitude => _treadKickAmplitude;
        public float KicksPerStroke => _kicksPerStroke;
    }
}
