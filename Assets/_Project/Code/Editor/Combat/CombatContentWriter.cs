using System;
using System.Collections.Generic;
using System.IO;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Раскладывает определения боевого контента по ассетам в папке и собирает из них каталог.</summary>
    /// <remarks>
    /// Файлы переписываются, а не создаются заново: на их GUID ссылаются <c>PlayerSettings</c>
    /// и <c>ActionPresentationCatalog</c>, и пересоздание молча обрывало эти ссылки.
    ///
    /// Удаляет писатель только свои ассеты — с меткой <see cref="GeneratedAssetLabel"/>. Определение,
    /// созданное руками, остаётся на диске с предупреждением: молча стереть его значило бы потерять
    /// работу. Ручной ассет другого вида на месте нового определения останавливает запись до
    /// любых изменений.
    /// </remarks>
    public sealed class CombatContentWriter
    {
        private const string DAMAGE_TYPES = "DamageTypes";
        private const string STATS = "Stats";
        private const string STATUSES = "Statuses";
        private const string PROJECTILES = "Projectiles";
        private const string ABILITIES = "Abilities";
        private const string ACTIONS = "Actions";
        private const string WEAPONS = "Weapons";
        private const string ZONES = "Zones";
        private const string EFFECT_SETS = "EffectSets";

        private readonly string _root;
        private readonly string _catalogPath;
        private readonly Dictionary<Object, Object> _assetOf = new Dictionary<Object, Object>();
        private readonly HashSet<string> _written = new HashSet<string>();

        public CombatContentWriter(string root, string catalogPath)
        {
            _root = root;
            _catalogPath = catalogPath;
        }

        /// <returns><c>false</c> — запись остановлена до изменений: ручной ассет стоит на пути нового определения.</returns>
        public bool TryWrite(CombatCatalogData definitions)
        {
            List<PlannedAsset> planned = Plan(definitions);
            List<string> blockers = HandMadeAssetsInTheWay(planned);

            if (blockers.Count > 0)
            {
                Debug.LogError(
                    "Combat content was not rebuilt: hand-made assets of another kind stand where generated definitions go. "
                    + "Rename or move them, or move their numbers into CombatCatalogDefaults:\n" + string.Join("\n", blockers)
                );

                return false;
            }

            foreach (PlannedAsset asset in planned)
                Write(asset);

            CombatCatalog catalog = LoadOrCreateCatalog();
            catalog.ApplyDefinitionsForAuthoring(definitions);
            EditorUtility.SetDirty(catalog);

            foreach (KeyValuePair<Object, Object> pair in _assetOf)
                Rebind(pair.Value);

            Rebind(catalog);
            RemoveOwnOrphans();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return true;
        }

        private List<PlannedAsset> Plan(CombatCatalogData definitions)
        {
            List<PlannedAsset> planned = new List<PlannedAsset>();
            AddPlanned(planned, DAMAGE_TYPES, definitions.DamageTypes);
            AddPlanned(planned, STATS, definitions.Stats);
            AddPlanned(planned, STATUSES, definitions.Statuses);
            AddPlanned(planned, EFFECT_SETS, definitions.EffectSets);
            AddPlanned(planned, PROJECTILES, definitions.Projectiles);
            AddPlanned(planned, ABILITIES, definitions.Abilities);
            AddPlanned(planned, ACTIONS, definitions.Actions);
            AddPlanned(planned, WEAPONS, definitions.Weapons);
            AddPlanned(planned, ZONES, definitions.Zones);

            return planned;
        }

        private void AddPlanned<T>(List<PlannedAsset> planned, string folder, IReadOnlyList<T> definitions) where T : CombatDefinition
        {
            foreach (T definition in definitions)
            {
                if (definition == null)
                    continue;

                string name = NameOf(definition);
                string path = $"{_root}/{folder}/{name}.asset";
                planned.Add(new PlannedAsset(definition, folder, name, path));
            }
        }

        private static List<string> HandMadeAssetsInTheWay(List<PlannedAsset> planned)
        {
            List<string> blockers = new List<string>();

            foreach (PlannedAsset asset in planned)
            {
                Object existing = AssetDatabase.LoadMainAssetAtPath(asset.Path);
                bool isOtherKind = existing != null && existing.GetType() != asset.Definition.GetType();

                if (isOtherKind && GeneratedAssetLabel.IsOn(existing) == false)
                    blockers.Add($"{asset.Path} is {existing.GetType().Name}, generated {asset.Definition.GetType().Name} needs this path");
            }

            return blockers;
        }

        private void Write(PlannedAsset planned)
        {
            EnsureFolder(planned.Folder);
            CombatDefinition asset = LoadOrCreateAssetOfType(planned.Path, planned.Definition.GetType());

            EditorUtility.CopySerialized(planned.Definition, asset);
            asset.name = planned.Name;
            EditorUtility.SetDirty(asset);
            GeneratedAssetLabel.PutOn(asset);
            _assetOf[planned.Definition] = asset;
            _written.Add(planned.Path);
        }

        /// <remarks>
        /// Ассет другого вида переписать нельзя: при смене вида (катана стала луком) свой файл создаётся
        /// заново с новым GUID, и ссылки на прежний придётся проставить руками — их пути пишутся в консоль.
        /// </remarks>
        private static CombatDefinition LoadOrCreateAssetOfType(string path, Type type)
        {
            CombatDefinition asset = AssetDatabase.LoadAssetAtPath<CombatDefinition>(path);
            bool hasOtherType = asset != null && asset.GetType() != type;

            if (hasOtherType)
            {
                WarnAboutBrokenReferences(path, asset.GetType(), type);
                AssetDatabase.DeleteAsset(path);
                asset = null;
            }

            if (asset != null)
                return asset;

            asset = (CombatDefinition)ScriptableObject.CreateInstance(type);
            AssetDatabase.CreateAsset(asset, path);

            return asset;
        }

        private static void WarnAboutBrokenReferences(string path, Type oldType, Type newType)
        {
            string guid = AssetDatabase.AssetPathToGUID(path);
            List<string> referencing = GuidReferenceFinder.FilesReferencing(guid);
            referencing.Remove(path);
            string files = referencing.Count == 0 ? "nothing" : string.Join("\n", referencing);

            Debug.LogWarning($"{path} changes kind from {oldType.Name} to {newType.Name} and gets a new GUID. References to fix by hand:\n{files}");
        }

        private CombatCatalog LoadOrCreateCatalog()
        {
            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(_catalogPath);

            if (catalog != null)
                return catalog;

            catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            AssetDatabase.CreateAsset(catalog, _catalogPath);

            return catalog;
        }

        /// <summary>Переводит ссылки скопированного объекта с определений в памяти на их файлы.</summary>
        /// <remarks>
        /// <see cref="EditorUtility.CopySerialized"/> копирует ссылки как есть: без этого прохода лук
        /// указывал бы на стрелу, живущую только до конца пересборки.
        /// </remarks>
        private void Rebind(Object asset)
        {
            SerializedObject serialized = new SerializedObject(asset);
            SerializedProperty property = serialized.GetIterator();
            bool changed = false;

            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference)
                    continue;

                Object value = property.objectReferenceValue;

                if (value == null || _assetOf.TryGetValue(value, out Object replacement) == false)
                    continue;

                property.objectReferenceValue = replacement;
                changed = true;
            }

            if (changed)
                serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <remarks>
        /// Папку целиком сносить нельзя: так однажды пропал руками настроенный <c>WeaponVisualCatalog.asset</c>.
        /// Ручное определение остаётся на диске, но в каталог не входит — игра его не видит, пока числа
        /// не перенесут в <c>CombatCatalogDefaults</c>.
        /// </remarks>
        private void RemoveOwnOrphans()
        {
            List<string> kept = new List<string>();
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(CombatDefinition), new[] { _root });

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (_written.Contains(path))
                    continue;

                if (GeneratedAssetLabel.IsOn(path))
                {
                    AssetDatabase.DeleteAsset(path);
                    Debug.Log("Removed generated combat definition that is no longer in CombatCatalogDefaults: " + path);
                }
                else
                {
                    kept.Add(path);
                }
            }

            if (kept.Count > 0)
            {
                Debug.LogWarning(
                    "Kept hand-made combat definitions that are not in CombatCatalogDefaults. They are not in the catalog, "
                    + "so the game does not see them; move their numbers into CombatCatalogDefaults:\n" + string.Join("\n", kept)
                );
            }
        }

        private static string NameOf(CombatDefinition definition)
        {
            bool isUnnamed = string.IsNullOrEmpty(definition.name);

            return isUnnamed ? $"{definition.GetType().Name}_{definition.Id}" : definition.name;
        }

        private void EnsureFolder(string folder)
        {
            string path = _root + "/" + folder;

            if (AssetDatabase.IsValidFolder(path))
                return;

            Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
        }

        private readonly struct PlannedAsset
        {
            public readonly CombatDefinition Definition;
            public readonly string Folder;
            public readonly string Name;
            public readonly string Path;

            public PlannedAsset(CombatDefinition definition, string folder, string name, string path)
            {
                Definition = definition;
                Folder = folder;
                Name = name;
                Path = path;
            }
        }
    }
}
