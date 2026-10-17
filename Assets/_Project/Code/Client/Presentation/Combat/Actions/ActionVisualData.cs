using System;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Scatter;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Что показывает визуальная инструкция действия, когда срабатывает её триггер.</summary>
    /// <remarks>
    /// Каждый вид — свой класс, а не один класс с необязательными полями: у префаба и у вспышки кубиков
    /// общего только место на теле.
    /// </remarks>
    [Serializable]
    public abstract class ActionVisualData
    {
    }

    [Serializable]
    public sealed class PrefabActionVisualData : ActionVisualData
    {
        private const float DEFAULT_LIFETIME_SECONDS = 1f;
        private const float SHORTEST_LIFETIME_SECONDS = 0.05f;

        [Tooltip("Where on the body the prefab appears. It does not follow the bone afterwards.")]
        [SerializeField] private ActionVisualPoint _point = new ActionVisualPoint();

        [Tooltip("What appears. Cosmetic only: the server never loads it.")]
        [SerializeField] private GameObject _prefab;

        [Tooltip("How long the prefab stays before it is removed, in seconds.")]
        [Min(SHORTEST_LIFETIME_SECONDS)] [SerializeField] private float _lifetimeSeconds = DEFAULT_LIFETIME_SECONDS;

        public PrefabActionVisualData()
        {
        }

        public PrefabActionVisualData(ActionVisualPoint point, GameObject prefab, float lifetimeSeconds)
        {
            _point = point;
            _prefab = prefab;
            _lifetimeSeconds = lifetimeSeconds;
        }

        public ActionVisualPoint Point => _point;
        public GameObject Prefab => _prefab;
        public float LifetimeSeconds => _lifetimeSeconds;
    }

    [Serializable]
    public sealed class VoxelBurstActionVisualData : ActionVisualData
    {
        [Tooltip("Where on the body the burst appears. It does not follow the bone afterwards.")]
        [SerializeField] private ActionVisualPoint _point = new ActionVisualPoint();

        [Tooltip("How the burst looks: cube count, size, colour, speed and lifetime.")]
        [SerializeField] private SparkVisual _burst = new SparkVisual();

        public VoxelBurstActionVisualData()
        {
        }

        public VoxelBurstActionVisualData(ActionVisualPoint point, SparkVisual burst)
        {
            _point = point;
            _burst = burst;
        }

        public ActionVisualPoint Point => _point;
        public SparkVisual Burst => _burst;
    }

    /// <summary>Разлёт вокселей из блока под точкой: земли — цвета блока, воды — брызгами, что пропадают в воде.</summary>
    [Serializable]
    public sealed class GroundScatterActionVisualData : ActionVisualData
    {
        private const int DEFAULT_SEARCH_BLOCKS = 3;
        private const int MIN_CUBES = 1;
        private const int MAX_CUBES = 200;
        private const int DEFAULT_CUBES = 36;
        private const float MIN_CUBE_SIZE = 0.01f;
        private const float DEFAULT_CUBE_SIZE = 0.15f;
        private const float DEFAULT_SPREAD_RADIUS = 0.4f;

        [Tooltip("Point near the body under which the ground is searched. It does not follow the bone afterwards.")]
        [SerializeField] private ActionVisualPoint _point = new ActionVisualPoint();

        [Tooltip("How many blocks down from the point the ground or water is searched. Nothing that close: no scatter.")]
        [Range(1, 8)] [SerializeField] private int _searchBlocks = DEFAULT_SEARCH_BLOCKS;

        [Tooltip("How many cubes fly out.")]
        [Range(MIN_CUBES, MAX_CUBES)] [SerializeField] private int _count = DEFAULT_CUBES;

        [Tooltip("Size of one cube in meters.")]
        [Min(MIN_CUBE_SIZE)] [SerializeField] private float _cubeSize = DEFAULT_CUBE_SIZE;

        [Tooltip("Cubes appear on the surface within this distance from the hit point, in meters, and fly away from it.")]
        [Min(0f)] [SerializeField] private float _spreadRadius = DEFAULT_SPREAD_RADIUS;

        [Tooltip("How the cubes fly away from the hit point, fall, lie and fade. Their colour is the colour of the ground or water block.")]
        [SerializeField] private VoxelScatterMotion _motion = new VoxelScatterMotion();

        public GroundScatterActionVisualData()
        {
        }

        public GroundScatterActionVisualData(ActionVisualPoint point, int count, float cubeSize)
        {
            _point = point;
            _count = count;
            _cubeSize = cubeSize;
        }

        public ActionVisualPoint Point => _point;
        public int SearchBlocks => _searchBlocks;
        public int Count => Mathf.Clamp(_count, MIN_CUBES, MAX_CUBES);
        public float CubeSize => Mathf.Max(_cubeSize, MIN_CUBE_SIZE);
        public float SpreadRadius => _spreadRadius;
        public VoxelScatterMotion Motion => _motion;

        public GroundScatterActionVisualData WithSpreadRadius(float radius)
        {
            _spreadRadius = radius;

            return this;
        }

        public GroundScatterActionVisualData WithMotion(VoxelScatterMotion motion)
        {
            _motion = motion;

            return this;
        }
    }
}
