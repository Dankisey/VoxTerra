using System;
using _Project.Code.EntryPoint.Installers;
using _Project.Code.Shared.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Однократно создаёт стартовый catalog M5 и назначает его текущему GameplayInstaller.</summary>
    public static class CombatCatalogAssetMenu
    {
        private const string SETTINGS_DIRECTORY = "Assets/_Project/Settings";
        private const string COMBAT_DIRECTORY_NAME = "Combat";
        private const string COMBAT_DIRECTORY = SETTINGS_DIRECTORY + "/" + COMBAT_DIRECTORY_NAME;
        private const string CATALOG_PATH = COMBAT_DIRECTORY + "/CombatCatalog.asset";

        [MenuItem("Tools/CubePG/Combat/Install M5 Combat Catalog")]
        public static void InstallM5CombatCatalog()
        {
            Scene scene = SceneManager.GetActiveScene();

            if (scene.isDirty)
                throw new InvalidOperationException("Сцена изменена. Сначала сохрани или отмени чужие правки, затем установи CombatCatalog.");

            EnsureCombatDirectory();

            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(CATALOG_PATH);

            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CombatCatalog>();
                AssetDatabase.CreateAsset(catalog, CATALOG_PATH);
            }

            catalog.ApplyM5BaselineForAuthoring();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);

            GameplayInstaller installer = UnityEngine.Object.FindFirstObjectByType<GameplayInstaller>();

            if (installer == null)
                throw new InvalidOperationException("В открытой сцене нет GameplayInstaller.");

            SerializedObject serializedInstaller = new SerializedObject(installer);
            SerializedProperty catalogProperty = serializedInstaller.FindProperty("_combatCatalog");

            if (catalogProperty == null)
                throw new InvalidOperationException("GameplayInstaller не содержит поле _combatCatalog.");

            catalogProperty.objectReferenceValue = catalog;
            serializedInstaller.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);

            Selection.activeObject = catalog;
        }

        private static void EnsureCombatDirectory()
        {
            if (AssetDatabase.IsValidFolder(COMBAT_DIRECTORY))
                return;

            AssetDatabase.CreateFolder(SETTINGS_DIRECTORY, COMBAT_DIRECTORY_NAME);
        }
    }
}
