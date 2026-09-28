using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Одна поза лука: где кисть с луком, куда смотрит его длинная ось и где кисть на тетиве.</summary>
    /// <remarks>
    /// Оси персонажа от ступней: X вправо, Y вверх, Z вперёд. Кистей две, и обе видны: левая держит
    /// лук, правая тянет тетиву. Точка тянущей кисти задаёт натяжение, а сам нок считает
    /// <c>BowMotion</c> по линии выстрела.
    /// </remarks>
    [Serializable]
    public sealed class BowPose
    {
        private const float MIN_DIRECTION_SQR_LENGTH = 1e-6f;

        [Tooltip("Where the hand holding the bow is, relative to the feet of the character, in meters.")]
        [SerializeField] private Vector3 _bowHand;

        [Tooltip("Which way the upper limb of the bow points. Length is ignored, only the direction matters.")]
        [SerializeField] private Vector3 _bowUp = Vector3.up;

        [Tooltip("Roll of the bow around its own length, in degrees.")]
        [SerializeField, Range(-180f, 180f)] private float _bowRollDegrees;

        [Tooltip("Where the hand pulling the string is, in meters. It sets how far and to which side the string is drawn; the actual nock is computed from the shot line.")]
        [SerializeField] private Vector3 _stringHand;

        [Tooltip("Forward lean of the body, in degrees.")]
        [SerializeField, Range(-60f, 60f)] private float _leanDegrees;

        [Tooltip("Twist of the spine and chest around the body, in degrees.")]
        [SerializeField, Range(-90f, 90f)] private float _twistDegrees;

        [Tooltip("Head tilt up or down, in degrees.")]
        [SerializeField, Range(-60f, 60f)] private float _headPitchDegrees;

        public BowPose()
        {
        }

        public BowPose(
            Vector3 bowHand,
            Vector3 stringHand,
            Vector3 bowUp,
            float bowRollDegrees = 0f,
            float leanDegrees = 0f,
            float twistDegrees = 0f,
            float headPitchDegrees = 0f
        )
        {
            _bowHand = bowHand;
            _stringHand = stringHand;
            _bowUp = bowUp;
            _bowRollDegrees = bowRollDegrees;
            _leanDegrees = leanDegrees;
            _twistDegrees = twistDegrees;
            _headPitchDegrees = headPitchDegrees;
        }

        public Vector3 BowHand => _bowHand;
        public Vector3 StringHand => _stringHand;

        /// <summary>Длинная ось лука. Нормализуется при чтении: в инспекторе её задают на глаз.</summary>
        public Vector3 BowUp => _bowUp.sqrMagnitude < MIN_DIRECTION_SQR_LENGTH ? Vector3.up : _bowUp.normalized;

        /// <summary>Поворот лука вокруг своей оси: им плоскость лука разворачивается к цели.</summary>
        public float BowRollDegrees => _bowRollDegrees;

        public float LeanDegrees => _leanDegrees;
        public float TwistDegrees => _twistDegrees;
        public float HeadPitchDegrees => _headPitchDegrees;
    }
}
