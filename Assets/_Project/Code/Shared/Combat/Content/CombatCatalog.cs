using _Project.Code.Shared.Combat.Aiming;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Content
{
    /// <summary>Серверный ассет с боевыми числами и стабильными идентификаторами.</summary>
    [CreateAssetMenu(fileName = "CombatCatalog", menuName = "CubePG/Combat/Combat Catalog")]
    public sealed class CombatCatalog : ScriptableObject
    {
        [Header("Combat camera and aim (shared with server)")]
        [Tooltip("Geometry of the combat camera and of the aim ray. The server reads it too, which is why it does not live in the local camera settings.")]
        [SerializeField] private CombatAimParams _aim = CombatAimParams.Default;

        [Header("Combat definitions")]
        [Tooltip("Definitions included in this session. Add authored assets explicitly, then validate the catalog from CubePG > Combat.")]
        [SerializeField] private CombatCatalogData _definitions = new CombatCatalogData();

        public CombatAimParams Aim => _aim;
        public CombatCatalogData Definitions => _definitions;

        /// <summary>Подменяет весь блок definition. Только для авторинга и тестов.</summary>
        public void ApplyDefinitionsForAuthoring(CombatCatalogData definitions)
        {
            _definitions = definitions ?? new CombatCatalogData();
        }
    }
}
