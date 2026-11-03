using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    [Serializable]
    public struct ColorRamp
    {
        public const int STEP_COUNT = 4;

        [Tooltip("Main color, also shown in the editor palette.")]
        [SerializeField] private Color _base;

        [Tooltip("Colors for darker accent voxels, from the first step to the last.")]
        [SerializeField] private Color _firstShade;
        [SerializeField] private Color _secondShade;
        [SerializeField] private Color _thirdShade;

        public ColorRamp(Color flat) : this(flat, flat, flat, flat)
        {
        }

        public ColorRamp(Color @base, Color firstShade, Color secondShade, Color thirdShade)
        {
            _base = @base;
            _firstShade = firstShade;
            _secondShade = secondShade;
            _thirdShade = thirdShade;
        }

        public readonly Color Base => _base;

        public readonly Color StepAt(int step)
        {
            return step switch
            {
                1 => _firstShade,
                2 => _secondShade,
                3 => _thirdShade,
                _ => _base
            };
        }
    }
}
