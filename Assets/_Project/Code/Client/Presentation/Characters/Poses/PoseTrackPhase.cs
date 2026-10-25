using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    [Serializable]
    public sealed class PoseTrackPhase
    {
        internal const string EASE_FIELD = nameof(_ease);
        internal const string HOLD_SHARE_FIELD = nameof(_holdShare);
        internal const string PARTS_FIELD = nameof(_parts);
        internal const string IS_CYCLE_FIELD = nameof(_isCycle);

        private const float MIN_EASE = 0.25f;
        private const float MAX_EASE = 4f;
        private const float EVEN_EASE = 1f;
        private const float MAX_HOLD_SHARE = 0.9f;

        [Tooltip("Name shown on the time line of the preview.")]
        [SerializeField] private string _name;

        [Tooltip("Shape of the movement in time. One is even; below one starts fast and brakes; above one starts slow and accelerates.")]
        [SerializeField, Range(MIN_EASE, MAX_EASE)] private float _ease = EVEN_EASE;

        [Tooltip("Share of the phase the pose simply stands still before the movement starts.")]
        [SerializeField, Range(0f, MAX_HOLD_SHARE)] private float _holdShare;

        [Tooltip("Parts of the body this phase moves. A part that is not listed is left to the poses below.")]
        [SerializeField] private PosePartMotion[] _parts = Array.Empty<PosePartMotion>();

        [SerializeField] private bool _isCycle;

        public PoseTrackPhase(string name, params PosePartMotion[] parts)
        {
            _name = name;
            _parts = parts;
        }

        public bool IsCycle => _isCycle;

        public string Name => _name;

        public float Ease => _ease < MIN_EASE ? EVEN_EASE : _ease;

        public float HoldShare => _holdShare <= 0f ? 0f : Mathf.Min(_holdShare, MAX_HOLD_SHARE);

        public PosePartMotion[] Parts => _parts ?? Array.Empty<PosePartMotion>();

        public PoseTrackPhase WithEase(float ease)
        {
            _ease = ease;

            return this;
        }

        public PoseTrackPhase WithHoldShare(float share)
        {
            _holdShare = share;

            return this;
        }

        public PoseTrackPhase WithCycle(bool isCycle = true)
        {
            _isCycle = isCycle;

            return this;
        }
    }
}
