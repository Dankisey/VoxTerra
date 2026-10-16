using System;
using _Project.Code.Client.Presentation.Combat.Feedback;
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
}
