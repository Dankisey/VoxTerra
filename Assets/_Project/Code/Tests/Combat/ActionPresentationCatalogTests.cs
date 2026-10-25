using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ActionPresentationCatalogTests
    {
        private readonly TestContentFinder _contentFinder = new TestContentFinder();

        [Test]
        public void Asset_EveryEntryShowsOneKnownCombatActionWithPose()
        {
            ActionPresentationCatalog presentation = _contentFinder.LoadGameplayAssets().ActionPresentationCatalog;
            CombatCatalog combat = _contentFinder.LoadGameplayAssets().CombatCatalog;
            HashSet<CombatActionDefinition> shown = new HashSet<CombatActionDefinition>();

            Assert.That(presentation, Is.Not.Null, "GameplayAssets has no action presentation catalog");
            Assert.That(combat, Is.Not.Null, "GameplayAssets has no combat catalog");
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
