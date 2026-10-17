using System;
using _Project.Code.Client.Presentation.Combat.Scatter;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Death
{
    /// <summary>Рассыпание тела на кубики при смерти: размер и число кубиков и их разлёт.</summary>
    [Serializable]
    public sealed class DeathShatterVisual
    {
        private const float MIN_CUBE_SIZE = 0.01f;
        private const int MIN_CUBES = 1;
        private const int MAX_CUBES = 400;
        private const float STANDARD_BODY_SCALE = 1f;

        [Tooltip("Size of one cube in meters for a body of the standard character height.")]
        [Min(MIN_CUBE_SIZE)] [SerializeField] private float _cubeSize = 0.1f;

        [Tooltip("A body taller than the standard character shatters into bigger cubes, and more of them, growing with its height up to this scale. Smaller bodies keep the standard cube and limit.")]
        [Min(STANDARD_BODY_SCALE)] [SerializeField] private float _maxBodyScale = 2.5f;

        [Tooltip("How many cubes one square meter of the visible body surface turns into.")]
        [Min(0f)] [SerializeField] private float _cubesPerSquareMeter = 40f;

        [Tooltip("Upper limit of cubes from one body of the standard character height. A bigger body raises it by its scale.")]
        [Range(MIN_CUBES, MAX_CUBES)] [SerializeField] private int _maxCubes = 180;

        [Tooltip("How the cubes fly away from the middle of the body, fall, lie and fade.")]
        [SerializeField] private VoxelScatterMotion _motion = new VoxelScatterMotion();

        public float CubeSize => Mathf.Max(_cubeSize, MIN_CUBE_SIZE);
        public float MaxBodyScale => Mathf.Max(_maxBodyScale, STANDARD_BODY_SCALE);
        public float CubesPerSquareMeter => _cubesPerSquareMeter;
        public int MaxCubes => Mathf.Clamp(_maxCubes, MIN_CUBES, MAX_CUBES);
        public VoxelScatterMotion Motion => _motion;
    }
}
