using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using NUnit.Framework;
using UnityEditor;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Настоящий каталог отображения действий: запись на боевое действие, и только на то, что есть в игре.</summary>
    /// <remarks>
    /// Ошибки здесь тихие: запись на действие, которого нет в боевом каталоге, просто никогда
    /// не найдётся, а вторая запись на то же действие спрячется за первой.
    /// </remarks>
    [TestFixture]
    public sealed class ActionPresentationCatalogTests
    {
        private const string PRESENTATION_CATALOG_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string COMBAT_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";

        [Test]
        public void Asset_EveryEntryShowsOneKnownCombatActionWithPose()
        {
            ActionPresentationCatalog presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_CATALOG_PATH);
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_CATALOG_PATH);
            HashSet<CombatActionDefinition> shown = new HashSet<CombatActionDefinition>();

            Assert.That(presentation, Is.Not.Null, PRESENTATION_CATALOG_PATH);
            Assert.That(combat, Is.Not.Null, COMBAT_CATALOG_PATH);
            Assert.That(presentation.Actions, Is.Not.Empty, "каталог отображения пуст");

            foreach (ActionPresentation entry in presentation.Actions)
            {
                Assert.That(entry, Is.Not.Null, "пустая запись");
                Assert.That(entry.Action, Is.Not.Null, "запись без боевого действия");
                Assert.That(entry.Pose, Is.Not.Null, entry.Action.name + ": нет позы");
                Assert.That(shown.Add(entry.Action), Is.True, entry.Action.name + ": две записи на одно действие");

                CombatActionDefinition known = combat.Definitions.ActionById(entry.Action.Id);

                Assert.That(known, Is.SameAs(entry.Action), entry.Action.name + ": действия нет в боевом каталоге");
            }
        }
    }
}
