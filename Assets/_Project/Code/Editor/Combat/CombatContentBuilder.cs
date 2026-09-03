using System.Collections.Generic;
using System.IO;
using _Project.Code.Shared.Combat;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Combat
{
    /// <summary>
    /// Раскладывает боевой контент по ассетам: по файлу на определение плюс один общий.
    /// </summary>
    /// <remarks>
    /// <b>Числа живут в <see cref="CombatCatalogDefaults"/>, а файлы производны от них.</b>
    /// Поэтому раскладку можно повторять: инструмент переписывает существующие файлы
    /// и убирает те, которых в наборе больше нет. Отсюда же правило, которое легко нарушить
    /// по невнимательности — <b>подобрал число в инспекторе, перенеси его в код той же
    /// задачей</b>, иначе следующий прогон молча вернёт прежнее значение.
    ///
    /// <b>Файл переписывается, а не создаётся заново, и это главное требование к инструменту.</b>
    /// Раньше он удалял ассеты и создавал их заново — с новыми GUID, — а на определения
    /// ссылаются файлы, которых он не касается: стартовый набор способностей
    /// в <c>PlayerSettings</c> и позы в <c>CombatAnimationCatalog</c>. Любая пересборка
    /// молча обрывала эти ссылки, и обнаруживалось это уже в игре.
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
        private const string WEAPONS = "Weapons";
        private const string ZONES = "Zones";

        [MenuItem("CubePG/Combat/Rebuild Combat Content")]
        public static void Rebuild()
        {
            CombatCatalogData definitions = CombatCatalogDefaults.CreateM5Baseline();
            Dictionary<Object, Object> assetOf = new Dictionary<Object, Object>();
            HashSet<string> written = new HashSet<string>();

            EnsureFolder(DAMAGE_TYPES);
            EnsureFolder(STATS);
            EnsureFolder(STATUSES);
            EnsureFolder(PROJECTILES);
            EnsureFolder(ABILITIES);
            EnsureFolder(WEAPONS);
            EnsureFolder(ZONES);

            Write(DAMAGE_TYPES, definitions.DamageTypes, assetOf, written);
            Write(STATS, definitions.Stats, assetOf, written);
            Write(STATUSES, definitions.Statuses, assetOf, written);
            Write(PROJECTILES, definitions.Projectiles, assetOf, written);
            Write(ABILITIES, definitions.Abilities, assetOf, written);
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

        /// <summary>Переписывает файл каждого определения, сохраняя его GUID.</summary>
        /// <remarks>
        /// Существующий ассет используется как оболочка: в него копируются поля собранного
        /// в памяти определения, а сам файл остаётся тем же. Ассет другого типа переписать
        /// нельзя, поэтому при смене вида (оружие ближнего боя стало луком) файл создаётся
        /// заново — вместе с новым GUID, и ссылки на него придётся проставить руками.
        /// </remarks>
        private static void Write<T>(
            string folder,
            IReadOnlyList<T> definitions,
            Dictionary<Object, Object> assetOf,
            HashSet<string> written) where T : CombatDefinition
        {
            for (int i = 0; i < definitions.Count; i++)
            {
                T definition = definitions[i];

                if (definition == null)
                    continue;

                string name = NameOf(definition);
                string path = ROOT + "/" + folder + "/" + name + ".asset";
                CombatDefinition asset = AssetDatabase.LoadAssetAtPath<CombatDefinition>(path);

                if (asset != null && asset.GetType() != definition.GetType())
                {
                    AssetDatabase.DeleteAsset(path);
                    asset = null;
                }

                if (asset == null)
                {
                    asset = (CombatDefinition)ScriptableObject.CreateInstance(definition.GetType());
                    AssetDatabase.CreateAsset(asset, path);
                }

                EditorUtility.CopySerialized(definition, asset);
                asset.name = name;
                EditorUtility.SetDirty(asset);
                assetOf[definition] = asset;
                written.Add(path);
            }
        }

        /// <summary>Переводит ссылки скопированного объекта с определений в памяти на их файлы.</summary>
        /// <remarks>
        /// <see cref="EditorUtility.CopySerialized"/> копирует ссылки как есть, а собранный
        /// в памяти граф ссылается сам на себя: без этого прохода лук указывал бы на стрелу,
        /// которая живёт только до конца пересборки, и после перезапуска редактора поле
        /// оказалось бы пустым. Проход идёт по всему дереву свойств, поэтому достаёт и ссылки
        /// внутри <c>SerializeReference</c>-эффектов.
        /// </remarks>
        private static void Rebind(Object asset, Dictionary<Object, Object> assetOf)
        {
            SerializedObject serialized = new SerializedObject(asset);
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

        /// <summary>Убирает определения, которых в наборе больше нет.</summary>
        /// <remarks>
        /// Убирать надо: переименованное или удалённое определение иначе остаётся лежать
        /// файлом, на который никто не ссылается, и однажды попадает в каталог по ошибке.
        /// Но сносить папку целиком нельзя — именно так этот инструмент однажды удалил
        /// <c>WeaponVisualCatalog.asset</c>, руками настроенные смещения моделей оружия,
        /// лежавшие в той же папке. Поэтому удаляются только ассеты того вида, который
        /// инструмент сам и пишет, и только те, которых он не написал в этот раз.
        /// </remarks>
        private static void RemoveOrphans(HashSet<string> written)
        {
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(CombatDefinition), new[] { ROOT });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);

                if (written.Contains(path) == false)
                    AssetDatabase.DeleteAsset(path);
            }
        }

        private static string NameOf(CombatDefinition definition)
        {
            return string.IsNullOrEmpty(definition.name)
                ? definition.GetType().Name + "_" + definition.Id
                : definition.name;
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
