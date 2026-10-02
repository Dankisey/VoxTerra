using System;
using _Project.Code.Client.Presentation.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Поза боевого действия существа: выпад тела, наклоны груди, шеи и головы и раскрытие пасти.</summary>
    /// <remarks>
    /// Углы — поверх позы покоя каждой кости, вокруг оси вправо в осях существа: плюс опускает нос,
    /// у челюсти плюс открывает пасть. Нулевая поза — стойка. Кости ведутся цепочкой: наклон груди
    /// уносит шею, наклон шеи — голову, поэтому голову, которая должна смотреть ровно, доворачивают
    /// обратно её собственным числом.
    /// </remarks>
    [Serializable]
    public struct CreatureActionPose
    {
        [Tooltip("How far the whole body moves along its heading, in meters. Minus pulls back, plus lunges forward. The legs step after it on their own.")]
        [SerializeField] private float _bodyForward;

        [Tooltip("Tilt of the chest, in degrees. Plus lowers the shoulders and carries the neck and the head down with them.")]
        [SerializeField] private float _chestPitchDegrees;

        [Tooltip("Tilt of the neck from its base, in degrees. Plus swings the head forward and down, minus raises it.")]
        [SerializeField] private float _neckPitchDegrees;

        [Tooltip("Tilt of the head on the neck, in degrees. Plus points the nose down, minus up.")]
        [SerializeField] private float _headPitchDegrees;

        [Tooltip("How wide the mouth is open, in degrees of the lower jaw. Zero is shut.")]
        [SerializeField] private float _jawOpenDegrees;

        public CreatureActionPose(
            float bodyForward,
            float chestPitchDegrees,
            float neckPitchDegrees,
            float headPitchDegrees,
            float jawOpenDegrees
        )
        {
            _bodyForward = bodyForward;
            _chestPitchDegrees = chestPitchDegrees;
            _neckPitchDegrees = neckPitchDegrees;
            _headPitchDegrees = headPitchDegrees;
            _jawOpenDegrees = jawOpenDegrees;
        }

        /// <summary>Стойка: тело на месте, кости в покое, пасть закрыта.</summary>
        public static CreatureActionPose Stance => default(CreatureActionPose);

        public float BodyForward => _bodyForward;
        public float ChestPitchDegrees => _chestPitchDegrees;
        public float NeckPitchDegrees => _neckPitchDegrees;
        public float HeadPitchDegrees => _headPitchDegrees;
        public float JawOpenDegrees => _jawOpenDegrees;

        public bool IsStance => Equals(Stance);

        public static CreatureActionPose Lerp(CreatureActionPose from, CreatureActionPose to, float share)
        {
            return new CreatureActionPose(
                math.lerp(from._bodyForward, to._bodyForward, share),
                math.lerp(from._chestPitchDegrees, to._chestPitchDegrees, share),
                math.lerp(from._neckPitchDegrees, to._neckPitchDegrees, share),
                math.lerp(from._headPitchDegrees, to._headPitchDegrees, share),
                math.lerp(from._jawOpenDegrees, to._jawOpenDegrees, share)
            );
        }

        /// <summary>Догоняет нужную позу по кадрам тем же законом, каким шагатель догоняет свои цели.</summary>
        /// <remarks>Нужен на стыках, которых поза не рисует: прерывание посреди замаха, фаза, увиденная с опозданием.</remarks>
        public static CreatureActionPose Smoothed(CreatureActionPose current, CreatureActionPose wanted, float deltaTime, float timeConstant)
        {
            return new CreatureActionPose(
                FootStepper.SmoothedScalar(current._bodyForward, wanted._bodyForward, deltaTime, timeConstant),
                FootStepper.SmoothedScalar(current._chestPitchDegrees, wanted._chestPitchDegrees, deltaTime, timeConstant),
                FootStepper.SmoothedScalar(current._neckPitchDegrees, wanted._neckPitchDegrees, deltaTime, timeConstant),
                FootStepper.SmoothedScalar(current._headPitchDegrees, wanted._headPitchDegrees, deltaTime, timeConstant),
                FootStepper.SmoothedScalar(current._jawOpenDegrees, wanted._jawOpenDegrees, deltaTime, timeConstant)
            );
        }
    }
}
