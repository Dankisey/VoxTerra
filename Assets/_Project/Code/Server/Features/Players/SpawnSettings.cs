using UnityEngine;

namespace _Project.Code.Server.Features.Players
{
    /// <remarks>Отдельно от <see cref="PlayerSettings"/>: это правила расселения в мире, а не персонаж.</remarks>
    [CreateAssetMenu(fileName = "SpawnSettings", menuName = "CubePG/Player/Spawn Settings")]
    public sealed class SpawnSettings : ScriptableObject
    {
        [Tooltip("Distance in meters between the spawn points of two players, so they never appear inside each other.")]
        [SerializeField, Min(0f)] private float _spacingBetweenPlayers = 2f;

        [Tooltip("How many points the spiral search tries before giving up and spawning at sea level.")]
        [SerializeField, Min(1)] private int _searchSteps = 64;

        [Tooltip("Distance in meters between two neighbouring points of the spiral search. Large on purpose: nearby columns almost always have the same height.")]
        [SerializeField, Min(1f)] private float _searchStepDistance = 16f;

        public float SpacingBetweenPlayers => _spacingBetweenPlayers;

        public int SearchSteps => _searchSteps;

        public float SearchStepDistance => _searchStepDistance;
    }
}
