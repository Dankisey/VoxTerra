using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    [Serializable]
    public sealed class GaitSet
    {
        private const int SLOWEST_GAIT = 0;

        [Tooltip("Gaits from the slowest to the fastest. The first one is used from standstill.")]
        [SerializeField] private List<Gait> _gaits = new List<Gait>();

        [Tooltip("How far below its threshold the speed must drop before a gait gives way to the slower one, in m/s.")]
        [Min(0f)]
        [SerializeField] private float _switchMargin = 0.3f;

        public GaitSet()
        {
        }

        public GaitSet(float switchMargin, params Gait[] gaits)
        {
            _switchMargin = switchMargin;
            _gaits = new List<Gait>(gaits);
        }

        public int Count => _gaits.Count;
        public float SwitchMargin => _switchMargin;
        public Gait this[int index] => _gaits[index];

        public int Select(int current, float speed)
        {
            if (_gaits.Count == 0)
                return SLOWEST_GAIT;

            int selected = math.clamp(current, SLOWEST_GAIT, _gaits.Count - 1);

            while (selected + 1 < _gaits.Count && speed >= _gaits[selected + 1].MinSpeed)
                selected++;

            while (selected > SLOWEST_GAIT && speed < _gaits[selected].MinSpeed - _switchMargin)
                selected--;

            return selected;
        }
    }
}
