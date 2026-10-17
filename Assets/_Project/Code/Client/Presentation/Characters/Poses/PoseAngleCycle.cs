using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Точная циклическая добавка к наклону или повороту части.</summary>
    [Serializable]
    public sealed class PoseAngleCycle
    {
        [SerializeField] private PoseAngleChannel _channel;
        [SerializeField] private PoseCycleClock _clock;
        [SerializeField] private PoseCycleWave _wave;
        [SerializeField, Min(0f)] private float _frequency = 1f;
        [SerializeField] private float _offset;
        [SerializeField, Range(PoseTrackSampler.MIN_PULSE_SHARE, 1f)] private float _pulseShare = 1f;
        [SerializeField] private float _positiveAmplitude;
        [SerializeField] private float _negativeAmplitude;

        public PoseAngleChannel Channel => _channel;
        public PoseCycleClock Clock => _clock;
        public PoseCycleWave Wave => _wave;
        public float Frequency => _frequency;
        public float Offset => _offset;
        public float PulseShare => _pulseShare;
        public float PositiveAmplitude => _positiveAmplitude;
        public float NegativeAmplitude => _negativeAmplitude;

        public static PoseAngleCycle Create(PoseAngleChannel channel, float amplitude)
        {
            return new PoseAngleCycle { _channel = channel, _positiveAmplitude = amplitude, _negativeAmplitude = amplitude };
        }

        public PoseAngleCycle WithNegativeAmplitude(float amplitude)
        {
            _negativeAmplitude = amplitude;

            return this;
        }

        public PoseAngleCycle WithClock(PoseCycleClock clock)
        {
            _clock = clock;

            return this;
        }

        public PoseAngleCycle WithWave(PoseCycleWave wave)
        {
            _wave = wave;

            return this;
        }

        public PoseAngleCycle WithFrequency(float frequency)
        {
            _frequency = frequency;

            return this;
        }

        public PoseAngleCycle WithOffset(float offset)
        {
            _offset = offset;

            return this;
        }

        /// <summary>Волна — импульс: синусоида на <paramref name="share"/> периода, дальше ноль до следующего.</summary>
        public PoseAngleCycle WithPulse(float share)
        {
            _wave = PoseCycleWave.Pulse;
            _pulseShare = share;

            return this;
        }
    }
}
