using System;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Content;
using UnityEditor;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Подключает готовый боевой каталог без сброса его определений и параметров прицеливания.</summary>
    public static class CombatCatalogAssetMenu
    {
        private const string CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string ROOT_FIELD = "_combatCatalog";

        [MenuItem("CubePG/Combat/Link Combat Catalog")]
        public static void Link()
        {
            using GameplayAssetsAssigner assigner = GameplayAssetsAssigner.LoadRequired(ROOT_FIELD);
            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(CATALOG_PATH);

            if (catalog == null)
                throw new InvalidOperationException("CombatCatalog is missing. Create a Combat Catalog asset and add its definitions in the Inspector.");

            CombatAuthoringMenu.ValidateRequired(catalog);

            AddressablesContentMenu.RegisterConfigs();
            assigner.Assign((ROOT_FIELD, catalog));

            Selection.activeObject = catalog;
        }
    }
}
