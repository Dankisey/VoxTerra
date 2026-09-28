using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Одна поза удара: где кисть, куда смотрит клинок и что делает корпус.</summary>
    /// <remarks>
    /// Оси персонажа от ступней: X вправо, Y вверх, Z вперёд — те же, что у мест кусков оружия
    /// и у коробки тела.
    /// </remarks>
    [Serializable]
    public sealed class StrikePose
    {
        private const float MIN_DIRECTION_SQR_LENGTH = 1e-6f;

        [Tooltip("Where the weapon hand is, relative to the feet of the character, in meters.")]
        [SerializeField] private Vector3 _hand;

        [Tooltip("Which way the blade points from the hand. Length is ignored, only the direction matters.")]
        [SerializeField] private Vector3 _bladeDirection = Vector3.up;

        [Tooltip("Roll of the blade around its own length, in degrees. This is which way the edge faces.")]
        [SerializeField, Range(-180f, 180f)] private float _bladeRollDegrees;

        [Tooltip("Forward lean of the body, in degrees.")]
        [SerializeField, Range(-60f, 60f)] private float _leanDegrees;

        [Tooltip("Twist of the spine and chest around the body, in degrees.")]
        [SerializeField, Range(-90f, 90f)] private float _twistDegrees;

        [Tooltip("Head tilt up or down, in degrees.")]
        [SerializeField, Range(-60f, 60f)] private float _headPitchDegrees;

        [Tooltip("Where the free hand is, in the same axes. Only read when the motion says it drives the off hand.")]
        [SerializeField] private Vector3 _offHand;

        public StrikePose()
        {
        }

        public StrikePose(
            Vector3 hand,
            Vector3 bladeDirection,
            float bladeRollDegrees = 0f,
            float leanDegrees = 0f,
            float twistDegrees = 0f,
            float headPitchDegrees = 0f,
            Vector3 offHand = default
        )
        {
            _hand = hand;
            _bladeDirection = bladeDirection;
            _bladeRollDegrees = bladeRollDegrees;
            _leanDegrees = leanDegrees;
            _twistDegrees = twistDegrees;
            _headPitchDegrees = headPitchDegrees;
            _offHand = offHand;
        }

        /// <summary>Точка хвата правой руки.</summary>
        public Vector3 Hand => _hand;

        /// <summary>Куда смотрит клинок. Нормализуется при чтении: в инспекторе его задают на глаз.</summary>
        public Vector3 BladeDirection =>
            _bladeDirection.sqrMagnitude < MIN_DIRECTION_SQR_LENGTH ? Vector3.up : _bladeDirection.normalized;

        /// <summary>Поворот клинка вокруг своей оси: им лезвие разворачивается к цели.</summary>
        public float BladeRollDegrees => _bladeRollDegrees;

        public float LeanDegrees => _leanDegrees;
        public float TwistDegrees => _twistDegrees;

        /// <summary>Встречный наклон головы: держит её горизонтально, когда корпус складывается.</summary>
        public float HeadPitchDegrees => _headPitchDegrees;

        /// <summary>Точка свободной кисти. Значима только у движения, которое её ведёт.</summary>
        public Vector3 OffHand => _offHand;
    }
}
