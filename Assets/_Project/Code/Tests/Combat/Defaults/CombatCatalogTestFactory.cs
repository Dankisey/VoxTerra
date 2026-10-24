using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using UnityEditor;

namespace _Project.Code.Tests.Combat.Defaults
{
    public static class CombatCatalogTestFactory
    {
        public static void ApplyBaseline(CombatCatalog catalog)
        {
            using (SerializedObject authoring = new SerializedObject(catalog))
            {
                authoring.FindProperty("_aim").boxedValue = CombatAimParams.Default;
                authoring.ApplyModifiedPropertiesWithoutUndo();
            }

            catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateBaseline());
        }
    }
}
