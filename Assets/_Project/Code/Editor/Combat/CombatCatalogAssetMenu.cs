using System;
using _Project.Code.Editor.Content;
using _Project.Code.EntryPoint.Content;
using _Project.Code.Shared.Combat.Content;
using UnityEditor;

namespace _Project.Code.Editor.Combat
{
    public sealed class CombatCatalogAssetMenu
    {
        private const string CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private readonly AddressablesContentMenu _addressablesContentMenu = new AddressablesContentMenu();
        private readonly CombatAuthoringMenu _combatAuthoringMenu = new CombatAuthoringMenu();
        private readonly GameplayAssetsAssignerLoader _gameplayAssetsAssignerLoader = new GameplayAssetsAssignerLoader();
        [MenuItem("VoxTerra/Combat/Link Combat Catalog")]
        public static void Link()
        {
            new CombatCatalogAssetMenu().RunLink();
        }

        public void RunLink()
        {
            using GameplayAssetsAssigner assigner = _gameplayAssetsAssignerLoader.LoadRequired(GameplayAssets.COMBAT_CATALOG_FIELD);
            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(CATALOG_PATH);

            if (catalog == null)
                throw new InvalidOperationException("CombatCatalog is missing. Create a Combat Catalog asset and add its definitions in the Inspector.");

            _combatAuthoringMenu.ValidateRequired(catalog);
            _addressablesContentMenu.RegisterConfigs();
            assigner.Assign((GameplayAssets.COMBAT_CATALOG_FIELD, catalog));

            Selection.activeObject = catalog;
        }
    }
}
