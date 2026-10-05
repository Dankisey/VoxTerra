using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Числа позы на планере и самого крыла. Только вид, симуляцию не меняют.</summary>
    [Serializable]
    public sealed class CharacterGlidePoseSettings
    {
        [Header("Fade")]
        [Tooltip("Time to blend into the gliding pose and unfold the wing after the glider opens, in seconds.")]
        [SerializeField, Min(0.01f)] private float _enterSeconds = 0.15f;

        [Tooltip("Time to blend back to the ordinary pose and fold the wing after the glider closes, in seconds.")]
        [SerializeField, Min(0.01f)] private float _exitSeconds = 0.2f;

        [Tooltip("How fast the shown nose angle and bank follow the simulation, in seconds. They arrive once per tick.")]
        [SerializeField, Min(0.01f)] private float _angleTimeConstant = 0.08f;

        [Header("Body")]
        [Tooltip("How far the body lies forward under the wing, in degrees from upright. 90 is flat, head first.")]
        [SerializeField, Range(0f, 90f)] private float _proneLeanDegrees = 75f;

        [Tooltip("Height above the feet origin the body turns around, in meters: about the chest, where the body hangs from the bar.")]
        [SerializeField, Min(0f)] private float _bodyPivotHeight = 1.3f;

        [Tooltip("Share of the body lean the head turns back, so the face looks ahead instead of down.")]
        [SerializeField, Range(0f, 1f)] private float _headUpShare = 0.7f;

        [Tooltip("Farthest a hand reaches from its shoulder to the bar, in meters. No upper arms are drawn, so it may be longer than the arm bone.")]
        [SerializeField, Min(0.1f)] private float _handReach = 1f;

        [Header("Legs")]
        [Tooltip("Share of the leg length from the hips to the ankle. The legs trail behind the body almost straight.")]
        [SerializeField, Range(0.1f, 1.5f)] private float _legLengthShare = 0.85f;

        [Tooltip("How far the feet sway in the wind, in meters.")]
        [SerializeField, Min(0f)] private float _legSway = 0.05f;

        [Tooltip("Time of one sway of the feet, in seconds.")]
        [SerializeField, Min(0.1f)] private float _swaySeconds = 1.6f;

        [Tooltip("Toes pointed back along the body, in degrees.")]
        [SerializeField, Range(0f, 90f)] private float _pointDegrees = 50f;

        [Header("Wing")]
        [Tooltip("Height of the wing above the body pivot along the glider up, in meters.")]
        [SerializeField, Min(0f)] private float _wingAbovePivot = 0.95f;

        [Tooltip("Width of the wing from tip to tip, in meters.")]
        [SerializeField, Min(0.1f)] private float _wingSpan = 3.2f;

        [Tooltip("Depth of the wing from front to back, in meters.")]
        [SerializeField, Min(0.1f)] private float _wingChord = 1f;

        [Tooltip("Thickness of the cloth, in meters.")]
        [SerializeField, Min(0.01f)] private float _wingThickness = 0.06f;

        [Tooltip("How far below the wing the hands hold the bar, in meters.")]
        [SerializeField, Min(0f)] private float _barBelowWing = 0.5f;

        [Tooltip("How far ahead of the wing middle the bar is, in meters.")]
        [SerializeField] private float _barForward = 0.2f;

        [Tooltip("Half the width of the bar, where the hands hold it, in meters.")]
        [SerializeField, Min(0f)] private float _barHalfWidth = 0.3f;

        [Tooltip("Thickness of the frame rods, in meters.")]
        [SerializeField, Min(0.01f)] private float _rodThickness = 0.05f;

        [SerializeField] private Color _clothColor = new Color(0.9f, 0.47f, 0.16f);
        [SerializeField] private Color _frameColor = new Color(0.24f, 0.2f, 0.18f);

        public float EnterSeconds => _enterSeconds;
        public float ExitSeconds => _exitSeconds;
        public float AngleTimeConstant => _angleTimeConstant;
        public float ProneLeanDegrees => _proneLeanDegrees;
        public float BodyPivotHeight => _bodyPivotHeight;
        public float HeadUpShare => _headUpShare;
        public float HandReach => _handReach;
        public float LegLengthShare => _legLengthShare;
        public float LegSway => _legSway;
        public float SwaySeconds => _swaySeconds;
        public float PointDegrees => _pointDegrees;
        public float WingAbovePivot => _wingAbovePivot;
        public float WingSpan => _wingSpan;
        public float WingChord => _wingChord;
        public float WingThickness => _wingThickness;
        public float BarBelowWing => _barBelowWing;
        public float BarForward => _barForward;
        public float BarHalfWidth => _barHalfWidth;
        public float RodThickness => _rodThickness;
        public Color ClothColor => _clothColor;
        public Color FrameColor => _frameColor;
    }
}
