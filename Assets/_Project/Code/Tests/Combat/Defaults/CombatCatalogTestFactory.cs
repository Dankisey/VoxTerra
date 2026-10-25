using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using UnityEditor;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat.Defaults
{
    public sealed class CombatCatalogTestFactory
    {
        private readonly CombatAimParamsCreator _combatAimParamsCreator;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatCatalogTestFactory()
        {
            _combatAimParamsCreator = _testComposition.Get<CombatAimParamsCreator>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
        }

        public void ApplyBaseline(CombatCatalog catalog)
        {
            using (SerializedObject authoring = new SerializedObject(catalog))
            {
                authoring.FindProperty(CombatCatalog.AIM_FIELD).boxedValue = _combatAimParamsCreator.Create();
                authoring.ApplyModifiedPropertiesWithoutUndo();
            }

            catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
        }
    }
}
