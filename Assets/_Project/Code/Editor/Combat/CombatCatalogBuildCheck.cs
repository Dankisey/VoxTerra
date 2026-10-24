using System;
using _Project.Code.Shared.Combat.Content;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace _Project.Code.Editor.Combat
{
    public sealed class CombatCatalogBuildCheck : IPreprocessBuildWithReport
    {
        private readonly CombatAuthoringMenu _combatAuthoringMenu = new CombatAuthoringMenu();
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            try
            {
                CombatCatalog catalog = _combatAuthoringMenu.LoadGameplayCatalog();
                _combatAuthoringMenu.ValidateRequired(catalog);
            }
            catch (InvalidOperationException exception)
            {
                throw new BuildFailedException(exception.Message);
            }
        }
    }
}
