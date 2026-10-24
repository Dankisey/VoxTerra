using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Validation;
using UnityEditor;

namespace _Project.Code.Editor.Combat
{
    public sealed class CombatCatalogAuthoringValidator
    {
        private readonly CombatIdRegistry _registry;
        private readonly CombatCatalogValidator _validator;
        private readonly CombatIdSpaceReader _combatIdSpaceReader = new CombatIdSpaceReader();
        public CombatCatalogAuthoringValidator(CombatIdRegistry registry, CombatCatalogValidator validator)
        {
            _registry = registry;
            _validator = validator;
        }

        public bool TryValidate(CombatCatalog catalog, List<string> errors)
        {
            int previousCount = errors.Count;

            if (catalog == null)
            {
                errors.Add("Combat Catalog is missing.");

                return false;
            }

            _validator.TryValidate(catalog.Definitions, catalog.Aim, errors);

            if (catalog.Definitions == null)
                return false;

            if (_registry == null)
                errors.Add("Combat ID Registry is missing; restore it from version control.");
            else
                _registry.TryValidate(errors);

            HashSet<CombatDefinition> definitions = CollectDefinitions(catalog.Definitions, errors);

            foreach (CombatDefinition definition in definitions)
            {
                ValidateReservation(definition, errors);
                ValidateReferences(definition, definitions, errors);
            }

            ValidateReferences(catalog, definitions, errors);

            return errors.Count == previousCount;
        }

        private void ValidateReservation(CombatDefinition definition, List<string> errors)
        {
            string path = AssetDatabase.GetAssetPath(definition);

            if (AssetDatabase.IsMainAsset(definition) == false)
            {
                errors.Add($"{definition.name}: definition must be a saved standalone asset.");

                return;
            }

            if (_registry == null)
                return;

            string guid = AssetDatabase.AssetPathToGUID(path);
            bool hasReservation = _registry.TryFindAsset(guid, out CombatIdRegistry.Reservation reservation);
            CombatIdSpace space = _combatIdSpaceReader.SpaceOf(definition);
            bool matches = hasReservation && reservation.Space == space && reservation.Id == definition.Id;

            if (matches == false)
                errors.Add($"{path}: ID does not match its reservation. Use Assign Free ID for a new asset; restore the ID of an existing asset.");
        }

        private HashSet<CombatDefinition> CollectDefinitions(CombatCatalogData data, List<string> errors)
        {
            HashSet<CombatDefinition> definitions = new HashSet<CombatDefinition>();
            AddDefinitions(definitions, data.Abilities);
            AddDefinitions(definitions, data.Actions);
            AddDefinitions(definitions, data.Statuses);
            AddDefinitions(definitions, data.Stats);
            AddDefinitions(definitions, data.DamageTypes);
            AddDefinitions(definitions, data.Weapons);
            AddDefinitions(definitions, data.Projectiles);
            AddDefinitions(definitions, data.Zones);
            AddDefinitions(definitions, data.EffectSets);

            foreach (CombatActionDefinition action in data.Actions)
            {
                if (action is AbilityDefinition)
                    errors.Add($"{action.name}: an ability belongs in Abilities, not Actions.");
            }

            return definitions;
        }

        private void AddDefinitions<T>(HashSet<CombatDefinition> definitions, IReadOnlyList<T> items) where T : CombatDefinition
        {
            foreach (T item in items)
            {
                if (item != null)
                    definitions.Add(item);
            }
        }

        private void ValidateReferences(UnityEngine.Object owner, HashSet<CombatDefinition> definitions, List<string> errors)
        {
            SerializedObject serialized = new SerializedObject(owner);
            SerializedProperty property = serialized.GetIterator();

            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference)
                    continue;

                CombatDefinition reference = property.objectReferenceValue as CombatDefinition;

                if (reference != null && definitions.Contains(reference) == false)
                    errors.Add($"{owner.name}.{property.propertyPath}: referenced asset {reference.name} is not included in the catalog.");
            }
        }
    }
}
