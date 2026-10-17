using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Точная циклическая добавка к точке: две полуволны могут иметь разные амплитуды.</summary>
    [Serializable]
    public sealed class PosePointCycle
    {
        [SerializeField] private PoseCycleClock _clock;
        [SerializeField] private PoseCycleWave _wave;
        [SerializeField, Min(0f)] private float _frequency = 1f;
        [SerializeField] private float _offset;
        [SerializeField, Range(PoseTrackSampler.MIN_PULSE_SHARE, 1f)] private float _pulseShare = 1f;
        [SerializeField] private Vector3 _positiveAmplitude;
        [SerializeField] private Vector3 _negativeAmplitude;
        [SerializeField] private bool _inWorldAxes;
        [SerializeField] private PoseCycleWeight _weight;

        public PoseCycleClock Clock => _clock;
        public PoseCycleWave Wave => _wave;
        public float Frequency => _frequency;
        public float Offset => _offset;
        public float PulseShare => _pulseShare;
        public Vector3 PositiveAmplitude => _positiveAmplitude;
        public Vector3 NegativeAmplitude => _negativeAmplitude;
        public bool InWorldAxes => _inWorldAxes;
        public PoseCycleWeight Weight => _weight;

        public static PosePointCycle Create(Vector3 amplitude)
        {
            return new PosePointCycle { _positiveAmplitude = amplitude, _negativeAmplitude = amplitude };
        }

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

        /// <summary>Волна — импульс: синусоида на <paramref name="share"/> периода, дальше ноль до следующего.</summary>
        public PosePointCycle WithPulse(float share)
        {
            _wave = PoseCycleWave.Pulse;
            _pulseShare = share;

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
