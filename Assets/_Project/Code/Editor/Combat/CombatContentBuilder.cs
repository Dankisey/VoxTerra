using _Project.Code.Shared.Combat;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Раскладывает боевой контент из <see cref="CombatCatalogDefaults"/> по ассетам.</summary>
    /// <remarks>
    /// Подобрал число в инспекторе — перенеси его в код той же задачей, иначе пересборка вернёт прежнее.
    /// Что пересборка вправе удалить и переписать — <see cref="CombatContentWriter"/>.
    /// </remarks>
    public static class CombatContentBuilder
    {
        private const string ROOT = "Assets/_Project/Settings/Combat";
        private const string CATALOG_PATH = ROOT + "/CombatCatalog.asset";

        [MenuItem("CubePG/Combat/Rebuild Combat Content")]
        public static void Rebuild()
        {
            CombatCatalogData definitions = CombatCatalogDefaults.CreateM5Baseline();
            CombatContentWriter writer = new CombatContentWriter(ROOT, CATALOG_PATH);

            if (writer.TryWrite(definitions))
                Debug.Log("Combat content rebuilt into " + ROOT);
        }
    }
}
