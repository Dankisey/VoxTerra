using _Project.Code.Shared.Combat.Aiming;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Content
{
    [CreateAssetMenu(fileName = "CombatCatalog", menuName = "VoxTerra/Combat/Combat Catalog")]
    public sealed class CombatCatalog : ScriptableObject
    {
        internal const string AIM_FIELD = nameof(_aim);

        [Header("Combat camera and aim (shared with server)")]
        [Tooltip("Geometry of the combat camera and of the aim ray. The server reads it too, which is why it does not live in the local camera settings.")]
        [SerializeField] private CombatAimParams _aim = new CombatAimParamsCreator().Create();

        [Header("Combat definitions")]
        [Tooltip("Definitions included in this session. Add authored assets explicitly, then validate the catalog from VoxTerra > Combat.")]
        [SerializeField] private CombatCatalogData _definitions = new CombatCatalogData();

        public CombatAimParams Aim => _aim;
        public CombatCatalogData Definitions => _definitions;

        public void ApplyDefinitionsForAuthoring(CombatCatalogData definitions)
        {
            _definitions = definitions ?? new CombatCatalogData();
        }
    }
}
