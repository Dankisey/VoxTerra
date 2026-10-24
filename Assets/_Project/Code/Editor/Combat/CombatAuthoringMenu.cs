using System;
using System.Collections.Generic;
using _Project.Code.Editor.Content;
using _Project.Code.EntryPoint.Content;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Validation;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Combat
{
    public sealed class CombatAuthoringMenu
    {
        private readonly AuthoringComposition _composition = new AuthoringComposition();
        public const string REGISTRY_PATH = "Assets/_Project/Editor/CombatIdRegistry.asset";
        public const string CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PROJECT_ROOT = "Assets/_Project";

        [MenuItem("VoxTerra/Combat/Assign Free ID")]
        public static void AssignFreeId()
        {
            new AuthoringComposition().Get<CombatAuthoringMenu>().RunAssignFreeId();
        }

        [MenuItem("VoxTerra/Combat/Assign Free ID", true)]
        private static bool CanAssignFreeId()
        {
            return new AuthoringComposition().Get<CombatAuthoringMenu>().RunCanAssignFreeId();
        }

        [MenuItem("VoxTerra/Combat/Validate Combat Catalog")]
        public static void ValidateCatalog()
        {
            new AuthoringComposition().Get<CombatAuthoringMenu>().RunValidateCatalog();
        }

        public void RunAssignFreeId()
        {
            CombatDefinition definition = Selection.activeObject as CombatDefinition;
            CombatIdAssigner assigner = new CombatIdAssigner(LoadRegistryRequired(), new CombatDefinitionAssets(PROJECT_ROOT));

            if (assigner.TryAssign(definition, out ushort id, out string error) == false)
                throw new InvalidOperationException(error);

            Debug.Log($"{definition.name}: stable combat ID {id} is reserved. Add the asset to its catalog list when ready.", definition);
        }

        private bool RunCanAssignFreeId()
        {
            return Selection.activeObject is CombatDefinition;
        }

        public void RunValidateCatalog()
        {
            CombatCatalog catalog = Selection.activeObject as CombatCatalog;

            if (catalog == null)
                catalog = LoadGameplayCatalog();

            ValidateRequired(catalog);
            CombatContentHash contentHash = _composition.Get<CombatContentHash>();
            ulong hash = contentHash.Compute(catalog.Definitions, catalog.Aim);
            Debug.Log($"Combat catalog is valid. Content hash: {hash}.", catalog);
        }

        public void ValidateRequired(CombatCatalog catalog)
        {
            List<string> errors = new List<string>();
            LastingEffectsValidator lastingEffects = _composition.Get<LastingEffectsValidator>();
            CombatDefinitionsValidator definitions = _composition.Get<CombatDefinitionsValidator>();
            CombatCatalogValidator catalogValidator = _composition.Get<CombatCatalogValidator>();
            CombatCatalogAuthoringValidator validator = new CombatCatalogAuthoringValidator(LoadRegistryRequired(), catalogValidator);

            if (validator.TryValidate(catalog, errors) == false)
                throw new InvalidOperationException("Combat catalog validation failed:\n" + string.Join("\n", errors));
        }

        public CombatCatalog LoadGameplayCatalog()
        {
            GameplayAssets root = AssetDatabase.LoadAssetAtPath<GameplayAssets>(AddressablesContentMenu.ROOT_PATH);

            if (root == null)
                throw new InvalidOperationException("GameplayAssets is missing: " + AddressablesContentMenu.ROOT_PATH);

            return root.CombatCatalog;
        }

        private CombatIdRegistry LoadRegistryRequired()
        {
            CombatIdRegistry registry = AssetDatabase.LoadAssetAtPath<CombatIdRegistry>(REGISTRY_PATH);

            if (registry == null)
                throw new InvalidOperationException("Combat ID Registry is missing. Restore " + REGISTRY_PATH + " from version control; recreating it would lose retired IDs.");

            return registry;
        }
    }
}
