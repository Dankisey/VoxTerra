using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    [Serializable]
    public sealed class PosePointCycle
    {
        internal const string CLOCK_FIELD = nameof(_clock);
        internal const string WAVE_FIELD = nameof(_wave);
        internal const string FREQUENCY_FIELD = nameof(_frequency);
        internal const string OFFSET_FIELD = nameof(_offset);
        internal const string PULSE_SHARE_FIELD = nameof(_pulseShare);
        internal const string FIRST_HALF_SHARE_FIELD = nameof(_firstHalfShare);
        internal const string POSITIVE_AMPLITUDE_FIELD = nameof(_positiveAmplitude);
        internal const string NEGATIVE_AMPLITUDE_FIELD = nameof(_negativeAmplitude);
        internal const string IN_WORLD_AXES_FIELD = nameof(_inWorldAxes);
        internal const string WEIGHT_FIELD = nameof(_weight);

        [SerializeField] private PoseCycleClock _clock;
        [SerializeField] private PoseCycleWave _wave;
        [SerializeField, Min(0f)] private float _frequency = 1f;
        [SerializeField] private float _offset;
        [SerializeField, Range(PoseTrackSampler.MIN_PULSE_SHARE, 1f)] private float _pulseShare = 1f;
        [Tooltip("Share of the period the first half of a sine or cosine wave takes; the second half takes the rest.")]
        [SerializeField, Range(PoseTrackSampler.MIN_FIRST_HALF_SHARE, PoseTrackSampler.MAX_FIRST_HALF_SHARE)]
        private float _firstHalfShare = PoseTrackSampler.EVEN_FIRST_HALF_SHARE;
        [SerializeField] private Vector3 _positiveAmplitude;
        [SerializeField] private Vector3 _negativeAmplitude;
        [SerializeField] private bool _inWorldAxes;
        [SerializeField] private PoseCycleWeight _weight;

        public PosePointCycle(Vector3 amplitude)
        {
            _positiveAmplitude = amplitude;
            _negativeAmplitude = amplitude;
        }

        public PoseCycleClock Clock => _clock;
        public PoseCycleWave Wave => _wave;
        public float Frequency => _frequency;
        public float Offset => _offset;
        public float PulseShare => _pulseShare;
        public float FirstHalfShare => _firstHalfShare;
        public Vector3 PositiveAmplitude => _positiveAmplitude;
        public Vector3 NegativeAmplitude => _negativeAmplitude;
        public bool InWorldAxes => _inWorldAxes;
        public PoseCycleWeight Weight => _weight;

        public PosePointCycle WithNegativeAmplitude(Vector3 amplitude)
        {
            _negativeAmplitude = amplitude;

            return this;
        }

        public PosePointCycle WithClock(PoseCycleClock clock)
        {
            _clock = clock;

            return this;
        }

        public PosePointCycle WithWave(PoseCycleWave wave)
        {
            _wave = wave;

            return this;
        }

        public PosePointCycle WithFrequency(float frequency)
        {
            _frequency = frequency;

            return this;
        }

        public PosePointCycle WithOffset(float offset)
        {
            _offset = offset;

            return this;
        }

        public PosePointCycle WithPulse(float share)
        {
            _wave = PoseCycleWave.Pulse;
            _pulseShare = share;

            return this;
        }

        public PosePointCycle WithFirstHalfShare(float share)
        {
            _firstHalfShare = share;

            return this;
        }

        public PosePointCycle InWorld(PoseCycleWeight weight)
        {
            _inWorldAxes = true;
            _weight = weight;

            return this;
        }
    }
}
