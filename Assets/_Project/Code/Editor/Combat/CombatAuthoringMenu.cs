using System;
using System.Collections.Generic;
using _Project.Code.Editor.Content;
using _Project.Code.EntryPoint.Content;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Точки входа Unity для авторинга; определения и баланс команды не пересобирают.</summary>
    /// <remarks>Статика требуется MenuItem; операции над данными выполняют отдельные экземпляры.</remarks>
    public static class CombatAuthoringMenu
    {
        public const string REGISTRY_PATH = "Assets/_Project/Editor/CombatIdRegistry.asset";
        public const string CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PROJECT_ROOT = "Assets/_Project";

        [MenuItem("CubePG/Combat/Assign Free ID")]
        public static void AssignFreeId()
        {
            CombatDefinition definition = Selection.activeObject as CombatDefinition;
            CombatIdAssigner assigner = new CombatIdAssigner(LoadRegistryRequired(), new CombatDefinitionAssets(PROJECT_ROOT));

            if (assigner.TryAssign(definition, out ushort id, out string error) == false)
                throw new InvalidOperationException(error);

            Debug.Log($"{definition.name}: stable combat ID {id} is reserved. Add the asset to its catalog list when ready.", definition);
        }

        [MenuItem("CubePG/Combat/Assign Free ID", true)]
        private static bool CanAssignFreeId()
        {
            return Selection.activeObject is CombatDefinition;
        }

        [MenuItem("CubePG/Combat/Validate Combat Catalog")]
        public static void ValidateCatalog()
        {
            CombatCatalog catalog = Selection.activeObject as CombatCatalog;

            if (catalog == null)
                catalog = LoadGameplayCatalog();

            ValidateRequired(catalog);
            ulong hash = CombatContentHash.Compute(catalog.Definitions, catalog.Aim);
            Debug.Log($"Combat catalog is valid. Content hash: {hash}.", catalog);
        }

        public static void ValidateRequired(CombatCatalog catalog)
        {
            List<string> errors = new List<string>();
            CombatCatalogAuthoringValidator validator = new CombatCatalogAuthoringValidator(LoadRegistryRequired());

            if (validator.TryValidate(catalog, errors) == false)
                throw new InvalidOperationException("Combat catalog validation failed:\n" + string.Join("\n", errors));
        }

        public static CombatCatalog LoadGameplayCatalog()
        {
            GameplayAssets root = AssetDatabase.LoadAssetAtPath<GameplayAssets>(AddressablesContentMenu.ROOT_PATH);

            if (root == null)
                throw new InvalidOperationException("GameplayAssets is missing: " + AddressablesContentMenu.ROOT_PATH);

            return root.CombatCatalog;
        }

        private static CombatIdRegistry LoadRegistryRequired()
        {
            CombatIdRegistry registry = AssetDatabase.LoadAssetAtPath<CombatIdRegistry>(REGISTRY_PATH);

            if (registry == null)
                throw new InvalidOperationException("Combat ID Registry is missing. Restore " + REGISTRY_PATH + " from version control; recreating it would lose retired IDs.");

            return registry;
        }
    }
}
