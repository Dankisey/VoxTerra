using UnityEngine;

namespace _Project.Code.Server.Features.Players
{
    /// <summary>
    /// Поиск точки, в которой игрок появляется в мире.
    /// </summary>
    /// <remarks>
    /// Отдельный ассет, а не часть <see cref="PlayerSettings"/>: эти числа описывают мир и
    /// правила расселения в нём, а не персонажа. Скорость, прыжок и габариты остаются там,
    /// потому что едут к клиенту в компонентах сущности; поиск точки не едет никуда — он
    /// целиком серверный и виден только в момент появления.
    ///
    /// Ассет серверный: клиент этих чисел не читает никогда.
    /// </remarks>
    [CreateAssetMenu(fileName = "SpawnSettings", menuName = "CubePG/Player/Spawn Settings")]
    public sealed class SpawnSettings : ScriptableObject
    {
        [Tooltip("Distance in meters between the spawn points of two players, so they never appear inside each other.")]
        [SerializeField, Min(0f)] private float _spacingBetweenPlayers = 2f;

        [Tooltip("How many points the spiral search tries before giving up and spawning at sea level.")]
        [SerializeField, Min(1)] private int _searchSteps = 64;

        [Tooltip("Distance in meters between two neighbouring points of the spiral search. Large on purpose: nearby columns almost always have the same height.")]
        [SerializeField, Min(1f)] private float _searchStepDistance = 16f;

        /// <summary>Расстояние между точками появления соседних игроков.</summary>
        public float SpacingBetweenPlayers => _spacingBetweenPlayers;

        /// <summary>Сколько точек по спирали пробуется, прежде чем сдаться и появиться на воде.</summary>
        public int SearchSteps => _searchSteps;

        /// <summary>Шаг спирали поиска суши в метрах.</summary>
        public float SearchStepDistance => _searchStepDistance;
    }
}
