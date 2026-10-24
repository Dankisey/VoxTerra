using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using NUnit.Framework;
using UnityEditor;

namespace _Project.Code.Tests.Combat
{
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
            Assert.That(presentation.Actions, Is.Not.Empty, "Presentation catalog is empty");

            foreach (ActionPresentation entry in presentation.Actions)
            {
                Assert.That(entry, Is.Not.Null, "Empty entry");
                Assert.That(entry.Action, Is.Not.Null, "Entry has no combat action");
                Assert.That(entry.Pose, Is.Not.Null, entry.Action.name + ": no pose");
                Assert.That(shown.Add(entry.Action), Is.True, entry.Action.name + ": duplicate entries for one action");

                CombatActionDefinition known = combat.Definitions.ActionById(entry.Action.Id);

                Assert.That(known, Is.SameAs(entry.Action), entry.Action.name + ": action is missing from the combat catalog");
            }
        }
    }
}
