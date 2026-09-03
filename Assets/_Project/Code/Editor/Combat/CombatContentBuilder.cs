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
    /// Поэтому раскладку можно повторять: инструмент убирает прежние определения и пишет
    /// их заново. Отсюда же правило, которое легко нарушить по невнимательности —
    /// <b>подобрал число в инспекторе, перенеси его в код той же задачей</b>, иначе
    /// следующий прогон молча вернёт прежнее значение.
    ///
    /// Ссылки между определениями собирает сам <see cref="CombatCatalogDefaults"/>, а
    /// <c>AssetDatabase.CreateAsset</c> сохраняет ровно те объекты, которые он связал, —
    /// поэтому после раскладки ссылки указывают на файлы, и делать это отдельным проходом
    /// не нужно.
    /// </remarks>
    public static class CombatContentBuilder
    {
        private const string ROOT = "Assets/_Project/Settings/Combat";
        private const string CATALOG_PATH = ROOT + "/CombatCatalog.asset";

        [MenuItem("CubePG/Combat/Rebuild Combat Content")]
        public static void Rebuild()
        {
            CombatCatalogData definitions = CombatCatalogDefaults.CreateM5Baseline();

            ClearDefinitions("Animations");
            ClearDefinitions("DamageTypes");
            ClearDefinitions("Stats");
            ClearDefinitions("Statuses");
            ClearDefinitions("Projectiles");
            ClearDefinitions("Abilities");
            ClearDefinitions("Weapons");

            Write("Animations", definitions.Animations);
            Write("DamageTypes", definitions.DamageTypes);
            Write("Stats", definitions.Stats);
            Write("Statuses", definitions.Statuses);
            Write("Projectiles", definitions.Projectiles);
            Write("Abilities", definitions.Abilities);
            Write("Weapons", definitions.Weapons);

            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(CATALOG_PATH);

            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CombatCatalog>();
                AssetDatabase.CreateAsset(catalog, CATALOG_PATH);
            }

            catalog.ApplyDefinitionsForAuthoring(definitions);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("Combat content rebuilt into " + ROOT);
        }

        private static void Write<T>(string folder, IReadOnlyList<T> definitions) where T : CombatDefinition
        {
            for (int i = 0; i < definitions.Count; i++)
            {
                T definition = definitions[i];

                if (definition == null)
                    continue;

                string name = string.IsNullOrEmpty(definition.name)
                    ? definition.GetType().Name + "_" + definition.Id
                    : definition.name;

                AssetDatabase.CreateAsset(definition, ROOT + "/" + folder + "/" + name + ".asset");
            }
        }

        /// <summary>
        /// Чистит папку от прежних определений, не трогая всё остальное.
        /// </summary>
        /// <remarks>
        /// Чистить надо: переименованное или удалённое определение иначе остаётся лежать
        /// файлом, на который никто не ссылается, и однажды попадает в каталог по ошибке.
        ///
        /// <b>Но сносить папку целиком нельзя.</b> Именно так этот инструмент однажды удалил
        /// <c>WeaponVisualCatalog.asset</c> — руками настроенные смещения моделей оружия,
        /// лежавшие в той же папке. Поэтому удаляются только ассеты того вида, который
        /// инструмент сам и пишет: чужой файл в папке переживает любую пересборку.
        /// </remarks>
        private static void ClearDefinitions(string folder)
        {
            string path = ROOT + "/" + folder;

            if (AssetDatabase.IsValidFolder(path) == false)
            {
                Directory.CreateDirectory(path);
                AssetDatabase.Refresh();

                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:" + nameof(CombatDefinition), new[] { path });

            for (int i = 0; i < guids.Length; i++)
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guids[i]));

            AssetDatabase.Refresh();
        }
    }
}
