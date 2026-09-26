using _Project.Code.Shared.Combat;
using UnityEditor;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Создаёт стартовый боевой каталог и назначает его <c>GameplayInstaller</c> открытой сцены.</summary>
    public static class CombatCatalogAssetMenu
    {
        private const string FOLDER_NAME = "Combat";
        private const string FILE_NAME = "CombatCatalog.asset";
        private const string INSTALLER_FIELD = "_combatCatalog";

        [MenuItem("Tools/CubePG/Combat/Install M5 Combat Catalog")]
        public static void InstallM5CombatCatalog()
        {
            InstallerFieldAssigner.RequireCleanScene();

            CombatCatalog catalog = SettingsAssetCreator.LoadOrCreate<CombatCatalog>(FOLDER_NAME, FILE_NAME);
            catalog.ApplyM5BaselineForAuthoring();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
            InstallerFieldAssigner.Assign(INSTALLER_FIELD, catalog);

            Selection.activeObject = catalog;
        }
    }
}
