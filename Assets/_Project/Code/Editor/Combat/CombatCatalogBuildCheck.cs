using _Project.Code.Shared.Combat.Content;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Не допускает в сборку каталог с неверными ссылками или номерами.</summary>
    public sealed class CombatCatalogBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            CombatCatalog catalog = CombatAuthoringMenu.LoadGameplayCatalog();
            CombatAuthoringMenu.ValidateRequired(catalog);
        }
    }
}
