using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Одна фаза удара: откуда, куда и по какой дуге.</summary>
    /// <remarks>
    /// Дуга — смещение контрольной точки, а не третья поза: прямая между началом и концом давала
    /// тычок вместо реза. Кисть и кончик клинка ведутся отдельными дугами — траекторию клинка
    /// задают прямо, а не выводят из поворота кисти.
    /// </remarks>
    [Serializable]
    public sealed class StrikePhaseMotion
    {
        private const float MIN_EASE = 0.25f;
        private const float MAX_EASE = 4f;
        private const float EVEN_EASE = 1f;
        private const float MAX_HOLD_SHARE = 0.9f;

        [Tooltip("Pose the phase starts from.")]
        [SerializeField] private StrikePose _from = new StrikePose();

        [Tooltip("Pose the phase ends at.")]
        [SerializeField] private StrikePose _to = new StrikePose();

        [Tooltip("How far the hand bows away from the straight line between the two poses, in meters. This is what makes a cut an arc rather than a slide.")]
        [SerializeField] private Vector3 _handArc;

        [Tooltip("How far the blade tip bows away from its straight line, in meters.")]
        [SerializeField] private Vector3 _tipArc;

        [Tooltip("Where the driven foot starts, relative to the feet of the character. Only read when the motion names a side.")]
        [SerializeField] private Vector3 _footFrom;

        [Tooltip("Where the driven foot ends.")]
        [SerializeField] private Vector3 _footTo;

        [Tooltip("How far the foot bows away from the straight line between the two points, in meters.")]
        [SerializeField] private Vector3 _footArc;

        [Tooltip("How far the free hand bows away from its straight line, in meters. Only read when the motion drives the off hand.")]
        [SerializeField] private Vector3 _offHandArc;

        [Tooltip("Tilt of the driven foot at the start of the phase, in degrees. Plus points the toes down, minus pulls them up towards the shin.")]
        [SerializeField, Range(-60f, 60f)] private float _footPitchFromDegrees;

        [Tooltip("Tilt of the driven foot at the end of the phase, in degrees.")]
        [SerializeField, Range(-60f, 60f)] private float _footPitchToDegrees;

        [Tooltip("Shape of the movement in time. One is even; below one starts fast and brakes; above one starts slow and accelerates.")]
        [SerializeField, Range(MIN_EASE, MAX_EASE)] private float _ease = EVEN_EASE;

        [Tooltip("Share of the phase the pose simply stands still before the movement starts. Used by the finish of the last strike: the pose holds, and only then the blade goes back into its sheath.")]
        [SerializeField, Range(0f, MAX_HOLD_SHARE)] private float _holdShare;

        public StrikePhaseMotion()
        {
        }

        public StrikePhaseMotion(
            StrikePose from,
            StrikePose to,
            Vector3 handArc,
            Vector3 tipArc,
            Vector3 footFrom = default,
            Vector3 footTo = default,
            Vector3 footArc = default,
            float ease = EVEN_EASE,
            float holdShare = 0f,
            float footPitchFromDegrees = 0f,
            float footPitchToDegrees = 0f,
            Vector3 offHandArc = default
        )
        {
            _from = from;
            _to = to;
            _handArc = handArc;
            _tipArc = tipArc;
            _footFrom = footFrom;
            _footTo = footTo;
            _footArc = footArc;
            _ease = ease;
            _holdShare = holdShare;
            _footPitchFromDegrees = footPitchFromDegrees;
            _footPitchToDegrees = footPitchToDegrees;
            _offHandArc = offHandArc;
        }

        public StrikePose From => _from;
        public StrikePose To => _to;

        /// <summary>Смещение контрольной точки дуги кисти.</summary>
        /// <remarks>Кривая квадратичная, поэтому сама середина отходит от прямой на половину смещения.</remarks>
        public Vector3 HandArc => _handArc;

        /// <summary>Смещение контрольной точки дуги кончика клинка.</summary>
        public Vector3 TipArc => _tipArc;

        public Vector3 FootFrom => _footFrom;
        public Vector3 FootTo => _footTo;
        public Vector3 FootArc => _footArc;

        /// <summary>Своя дуга второй кисти: руки в жесте расходятся, а прямая часто проходит сквозь голову.</summary>
        public Vector3 OffHandArc => _offHandArc;

        /// <summary>Наклон ведомой стопы в начале фазы. Плюс — носок вниз, минус — на себя.</summary>
        public float FootPitchFromDegrees => _footPitchFromDegrees;

        public float FootPitchToDegrees => _footPitchToDegrees;

        /// <summary>У замаха больше единицы — разгон, у отхода меньше — торможение.</summary>
        public float Ease => _ease < MIN_EASE ? EVEN_EASE : _ease;

        /// <summary>Доля фазы, которую поза стоит до начала движения: так фиксация держит импакт до ното.</summary>
        public float HoldShare => _holdShare <= 0f ? 0f : Mathf.Min(_holdShare, MAX_HOLD_SHARE);
    }
}
