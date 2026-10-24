using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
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
}
