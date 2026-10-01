using System.Collections.Generic;
using System.IO;
using _Project.Code.Shared.Combat;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Раскладывает боевой контент из <see cref="CombatCatalogDefaults"/> по ассетам.</summary>
    /// <remarks>
    /// Подобрал число в инспекторе — перенеси его в код той же задачей, иначе пересборка вернёт прежнее.
    /// Файлы переписываются, а не создаются заново: на их GUID ссылаются <c>PlayerSettings</c>
    /// и <c>ActionPresentationCatalog</c>, и пересоздание молча обрывало эти ссылки.
    /// </remarks>
    public static class CombatContentBuilder
    {
        private const string ROOT = "Assets/_Project/Settings/Combat";
        private const string CATALOG_PATH = ROOT + "/CombatCatalog.asset";
        private const string DAMAGE_TYPES = "DamageTypes";
        private const string STATS = "Stats";
        private const string STATUSES = "Statuses";
        private const string PROJECTILES = "Projectiles";
        private const string ABILITIES = "Abilities";
        private const string ACTIONS = "Actions";
        private const string WEAPONS = "Weapons";
        private const string ZONES = "Zones";
        private const string EFFECT_SETS = "EffectSets";

        [MenuItem("CubePG/Combat/Rebuild Combat Content")]
        public static void Rebuild()
        {
            CombatCatalogData definitions = CombatCatalogDefaults.CreateM5Baseline();
            Dictionary<Object, Object> assetOf = new();
            HashSet<string> written = new();

            EnsureFolder(DAMAGE_TYPES);
            EnsureFolder(STATS);
            EnsureFolder(STATUSES);
            EnsureFolder(PROJECTILES);
            EnsureFolder(ABILITIES);
            EnsureFolder(ACTIONS);
            EnsureFolder(WEAPONS);
            EnsureFolder(ZONES);
            EnsureFolder(EFFECT_SETS);

            Write(DAMAGE_TYPES, definitions.DamageTypes, assetOf, written);
            Write(STATS, definitions.Stats, assetOf, written);
            Write(STATUSES, definitions.Statuses, assetOf, written);
            Write(EFFECT_SETS, definitions.EffectSets, assetOf, written);
            Write(PROJECTILES, definitions.Projectiles, assetOf, written);
            Write(ABILITIES, definitions.Abilities, assetOf, written);
            Write(ACTIONS, definitions.Actions, assetOf, written);
            Write(WEAPONS, definitions.Weapons, assetOf, written);
            Write(ZONES, definitions.Zones, assetOf, written);

            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(CATALOG_PATH);

            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CombatCatalog>();
                AssetDatabase.CreateAsset(catalog, CATALOG_PATH);
            }

            catalog.ApplyDefinitionsForAuthoring(definitions);
            EditorUtility.SetDirty(catalog);

            foreach (KeyValuePair<Object, Object> pair in assetOf)
                Rebind(pair.Value, assetOf);

            Rebind(catalog, assetOf);
            RemoveOrphans(written);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("Combat content rebuilt into " + ROOT);
        }

        /// <remarks>
        /// Ассет другого типа переписать нельзя: при смене вида (катана стала луком) файл создаётся
        /// заново с новым GUID, и ссылки на него придётся проставить руками.
        /// </remarks>
        private static void Write<T>(
            string folder,
            IReadOnlyList<T> definitions,
            Dictionary<Object, Object> assetOf,
            HashSet<string> written
        ) where T : CombatDefinition
        {
            foreach (T definition in definitions)
            {
                if (definition == null)
                    continue;

                string name = NameOf(definition);
                string path = $"{ROOT}/{folder}/{name}.asset";
                CombatDefinition asset = LoadOrCreateAssetOfType(path, definition.GetType());

                EditorUtility.CopySerialized(definition, asset);
                asset.name = name;
                EditorUtility.SetDirty(asset);
                assetOf[definition] = asset;
                written.Add(path);
            }
        }

        private static CombatDefinition LoadOrCreateAssetOfType(string path, System.Type type)
        {
            CombatDefinition asset = AssetDatabase.LoadAssetAtPath<CombatDefinition>(path);
            bool hasOtherType = asset != null && asset.GetType() != type;

            if (hasOtherType)
            {
                AssetDatabase.DeleteAsset(path);
                asset = null;
            }

            if (asset != null)
                return asset;

            asset = (CombatDefinition)ScriptableObject.CreateInstance(type);
            AssetDatabase.CreateAsset(asset, path);

            return asset;
        }

        /// <summary>Переводит ссылки скопированного объекта с определений в памяти на их файлы.</summary>
        /// <remarks>
        /// <see cref="EditorUtility.CopySerialized"/> копирует ссылки как есть: без этого прохода лук
        /// указывал бы на стрелу, живущую только до конца пересборки.
        /// </remarks>
        private static void Rebind(Object asset, Dictionary<Object, Object> assetOf)
        {
            SerializedObject serialized = new(asset);
            SerializedProperty property = serialized.GetIterator();
            bool changed = false;

            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference)
                    continue;

                Object value = property.objectReferenceValue;

                if (value == null || assetOf.TryGetValue(value, out Object replacement) == false)
                    continue;

                property.objectReferenceValue = replacement;
                changed = true;
            }

            if (changed)
                serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <remarks>
        /// Удаляются только определения, не написанные в этот раз. Папку целиком сносить нельзя:
        /// так однажды пропал руками настроенный <c>WeaponVisualCatalog.asset</c>.
        /// </remarks>
        private static void RemoveOrphans(HashSet<string> written)
        {
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(CombatDefinition), new[] { ROOT });

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (written.Contains(path) == false)
                    AssetDatabase.DeleteAsset(path);
            }
        }

        private static string NameOf(CombatDefinition definition)
        {
            bool isUnnamed = string.IsNullOrEmpty(definition.name);

            return isUnnamed ? $"{definition.GetType().Name}_{definition.Id}" : definition.name;
        }

        private static void EnsureFolder(string folder)
        {
            string path = ROOT + "/" + folder;

            if (AssetDatabase.IsValidFolder(path))
                return;

            Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
        }
    }
}
