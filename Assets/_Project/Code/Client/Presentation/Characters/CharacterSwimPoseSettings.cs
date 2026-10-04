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

        [Header("Bobbing")]
        [Tooltip("How far the body bobs up and down on the water, in meters. Only the look: the collision box stays put.")]
        [SerializeField, Min(0f)] private float _bobHeight = 0.04f;

        [Tooltip("Seconds of one bob up and down.")]
        [SerializeField, Min(0.1f)] private float _bobSeconds = 2.2f;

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

        [Tooltip("Share of leg reach between the hips and the ankles: the legs are tucked close to the body, as in a jump.")]
        [SerializeField, Range(0.3f, 1f)] private float _legLengthShare = 0.5f;

        [Tooltip("Share by which the legs of a leaning body sag toward straight down, so the feet stay in the water.")]
        [SerializeField, Range(0f, 1f)] private float _legSagShare = 0.2f;

        [Tooltip("How far back from the body line the legs bend, as a share of the leg direction.")]
        [SerializeField, Range(0f, 1f)] private float _legBackShare = 0.2f;

        [Tooltip("Toes pointed from the standing foot, in degrees: a swimmer stretches them along the leg.")]
        [SerializeField, Range(0f, 90f)] private float _pointDegrees = 45f;

        [Tooltip("How far behind the foot center its ankle is, in meters: the kick turns the foot around the ankle, the upper back edge, not its center.")]
        [SerializeField, Min(0f)] private float _ankleBack = 0.08f;

        [Tooltip("How far the foot turns up and down in a kick while swimming, in degrees.")]
        [SerializeField, Range(0f, 60f)] private float _kickDegrees = 30f;

        [Tooltip("How far the foot turns in a kick while treading water, in degrees.")]
        [SerializeField, Range(0f, 60f)] private float _treadKickDegrees = 15f;

        [Tooltip("Travel of the foot along the belly in a kick while swimming, in meters. The foot also turns around its ankle.")]
        [SerializeField, Min(0f)] private float _kickTravel = 0.15f;

        [Tooltip("Travel of the foot in a kick while treading water, in meters.")]
        [SerializeField, Min(0f)] private float _treadKickTravel = 0.08f;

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
        public float BobHeight => _bobHeight;
        public float BobSeconds => _bobSeconds;
        public float StrokeSeconds => _strokeSeconds;
        public float TreadSeconds => _treadSeconds;
        public float StrokeReach => _strokeReach;
        public float StrokeDepth => _strokeDepth;
        public float HandSide => _handSide;
        public float TreadHandForward => _treadHandForward;
        public float TreadHandSweep => _treadHandSweep;
        public float LegLengthShare => _legLengthShare;
        public float LegSagShare => _legSagShare;
        public float LegBackShare => _legBackShare;
        public float AnkleBack => _ankleBack;
        public float PointDegrees => _pointDegrees;
        public float KickDegrees => _kickDegrees;
        public float TreadKickDegrees => _treadKickDegrees;
        public float KickTravel => _kickTravel;
        public float TreadKickTravel => _treadKickTravel;
        public float KicksPerStroke => _kicksPerStroke;
    }
}
