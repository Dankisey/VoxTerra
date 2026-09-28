using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Одна фаза выстрела: откуда, куда, по какой дуге и с каким разгоном.</summary>
    /// <remarks>
    /// Дуги нужны телу, а не рисунку: прямая от лука до плеча проходит сквозь грудь, и кисть
    /// обходит корпус снаружи смещением контрольной точки.
    /// </remarks>
    [Serializable]
    public sealed class BowPhaseMotion
    {
        private const float MIN_EASE = 0.25f;
        private const float MAX_EASE = 4f;
        private const float EVEN_EASE = 1f;

        [Tooltip("Pose the phase starts from.")]
        [SerializeField] private BowPose _from = new BowPose();

        [Tooltip("Pose the phase ends at.")]
        [SerializeField] private BowPose _to = new BowPose();

        [Tooltip("How far the bow hand bows away from the straight line between the two poses, in meters.")]
        [SerializeField] private Vector3 _bowHandArc;

        [Tooltip("How far the string hand bows away from its straight line, in meters.")]
        [SerializeField] private Vector3 _stringHandArc;

        [Tooltip("Shape of the movement in time. One is even; below one starts fast and brakes; above one starts slow and accelerates.")]
        [SerializeField, Range(MIN_EASE, MAX_EASE)] private float _ease = EVEN_EASE;

        public BowPhaseMotion()
        {
        }

        public BowPhaseMotion(
            BowPose from,
            BowPose to,
            Vector3 bowHandArc = default,
            Vector3 stringHandArc = default,
            float ease = EVEN_EASE
        )
        {
            _from = from;
            _to = to;
            _bowHandArc = bowHandArc;
            _stringHandArc = stringHandArc;
            _ease = ease;
        }

        public BowPose From => _from;
        public BowPose To => _to;

        /// <summary>Смещение контрольной точки дуги кисти с луком.</summary>
        public Vector3 BowHandArc => _bowHandArc;

        /// <summary>Смещение контрольной точки дуги тянущей кисти: ею она обходит корпус.</summary>
        public Vector3 StringHandArc => _stringHandArc;

        /// <summary>У натяжения больше единицы — нарастающее усилие, у выпуска меньше — мгновенный сброс.</summary>
        public float Ease => _ease < MIN_EASE ? EVEN_EASE : _ease;
    }
}
