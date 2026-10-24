using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    [Serializable]
    public sealed class Gait
    {
        [Tooltip("Name for the inspector and for debug output. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Speed from which this gait switches on, in m/s.")]
        [Min(0f)]
        [SerializeField] private float _minSpeed;

        [Tooltip("Share of the cycle a foot spends in the air.")]
        [Range(0.05f, 0.95f)]
        [SerializeField] private float _swingShare = 0.35f;

        [Tooltip("How many feet may be in the air at the same moment.")]
        [Min(1)]
        [SerializeField] private int _maxLegsInAir = 1;

        [Tooltip("Where in the cycle each leg lifts, as a share from 0 to 1. Left and right of the front pair first.")]
        [SerializeField] private float[] _phases = Array.Empty<float>();

        [Tooltip("How far the body rocks front to back once per cycle, in degrees. Zero keeps it level.")]
        [Min(0f)]
        [SerializeField] private float _bodyWaveDegrees;

        public Gait()
        {
        }

        public Gait(string name, float minSpeed, float swingShare, int maxLegsInAir, params float[] phases)
        {
            _name = name;
            _minSpeed = minSpeed;
            _swingShare = swingShare;
            _maxLegsInAir = maxLegsInAir;
            _phases = phases;
        }

        public string Name => _name;
        public float MinSpeed => _minSpeed;
        public float SwingShare => _swingShare;
        public int MaxLegsInAir => _maxLegsInAir;
        public IReadOnlyList<float> Phases => _phases;

        public float BodyWaveDegrees => _bodyWaveDegrees;

        public Gait WithBodyWaveDegrees(float degrees)
        {
            _bodyWaveDegrees = degrees;

            return this;
        }
    }
}
