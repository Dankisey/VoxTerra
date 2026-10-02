using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Одна фаза укуса: к какой позе она приводит и с каким разгоном.</summary>
    /// <remarks>
    /// Начала у фазы нет — она начинается там, где кончилась предыдущая, а замах — со стойки.
    /// Так поза не рвётся на стыке фаз, и одно число не приходится держать в двух местах.
    /// </remarks>
    [Serializable]
    public sealed class CreatureBitePhase
    {
        private const float MIN_EASE = 0.25f;
        private const float MAX_EASE = 4f;
        private const float EVEN_EASE = 1f;
        private const float MAX_HOLD_SHARE = 0.9f;

        [Tooltip("Pose the phase ends at.")]
        [SerializeField] private CreatureActionPose _to;

        [Tooltip("Shape of the movement in time. One is even; below one starts fast and brakes; above one starts slow and accelerates.")]
        [SerializeField, Range(MIN_EASE, MAX_EASE)] private float _ease = EVEN_EASE;

        [Tooltip("Share of the phase the pose simply stands still before the movement starts.")]
        [SerializeField, Range(0f, MAX_HOLD_SHARE)] private float _holdShare;

        public CreatureBitePhase()
        {
        }

        public CreatureBitePhase(CreatureActionPose to, float ease, float holdShare = 0f)
        {
            _to = to;
            _ease = ease;
            _holdShare = holdShare;
        }

        public CreatureActionPose To => _to;

        /// <summary>Меньше единицы — рывок с торможением, больше — разгон.</summary>
        public float Ease => _ease < MIN_EASE ? EVEN_EASE : _ease;

        public float HoldShare => _holdShare <= 0f ? 0f : Mathf.Min(_holdShare, MAX_HOLD_SHARE);
    }
}
