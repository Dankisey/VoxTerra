using UnityEngine;

namespace _Project.Code.Shared.Navigation
{

    [CreateAssetMenu(fileName = "PathSearchSettings", menuName = "VoxTerra/Mobs/Path Search Settings")]
    public sealed class PathSearchSettings : ScriptableObject
    {
        private const int DEFAULT_MAX_VISITED_NODES = 1000;
        private const int DEFAULT_SEARCHES_PER_TICK = 8;

        [Tooltip("How many blocks one search may look at before it gives up and returns the way to the closest block it found. Higher finds longer detours but costs more server time when there is no way at all.")]
        [Min(1)] [SerializeField] private int _maxVisitedNodes = DEFAULT_MAX_VISITED_NODES;

        [Tooltip("How many searches the server runs in one tick. The rest wait for the next ticks, oldest first.")]
        [Min(1)] [SerializeField] private int _searchesPerTick = DEFAULT_SEARCHES_PER_TICK;

        public int MaxVisitedNodes => _maxVisitedNodes;

        public int SearchesPerTick => _searchesPerTick;

        public void ApplyForTests(int maxVisitedNodes, int searchesPerTick)
        {
            _maxVisitedNodes = maxVisitedNodes;
            _searchesPerTick = searchesPerTick;
        }
    }
}
