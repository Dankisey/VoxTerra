using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Серверный ассет с боевыми числами и стабильными идентификаторами.</summary>
    [CreateAssetMenu(fileName = "CombatCatalog", menuName = "CubePG/Combat/Combat Catalog")]
    public sealed class CombatCatalog : ScriptableObject
    {
        [Header("Combat camera and aim (shared with server)")]
        [Tooltip("Geometry of the combat camera and of the aim ray. The server reads it too, which is why it does not live in the local camera settings.")]
        [SerializeField] private CombatAimParams _aim = CombatAimParams.Default;

        [Header("Combat definitions")]
        [Tooltip("Everything the combat simulation reads. Rebuilt from code by CubePG > Combat > Rebuild Combat Content.")]
        [SerializeField] private CombatCatalogData _definitions = new CombatCatalogData();

        public CombatAimParams Aim => _aim;
        public CombatCatalogData Definitions => _definitions;

        [ContextMenu("Apply M5 Baseline")]
        public void ApplyM5BaselineForAuthoring()
        {
            _aim = CombatAimParams.Default;
            _definitions = CombatCatalogDefaults.CreateM5Baseline();
        }

        /// <summary>Подменяет весь блок definition. Только для авторинга и тестов.</summary>
        /// <remarks>
        /// Собрать способность из данных обязано быть можно без строки кода, и тест той же
        /// дорогой проверяет, что новая комбинация эффектов работает без нового runtime-класса.
        /// </remarks>
        public void ApplyDefinitionsForAuthoring(CombatCatalogData definitions)
        {
            _definitions = definitions ?? new CombatCatalogData();
        }
    }
}
