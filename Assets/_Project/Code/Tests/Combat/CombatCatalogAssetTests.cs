using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Validation;
using NUnit.Framework;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;
using _Project.Code.Tests.Infrastructure;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatCatalogAssetTests
    {
        private readonly CombatContentHash _contentHash;
        private readonly CombatCatalogValidator _catalogValidator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        public CombatCatalogAssetTests()
        {
            _contentHash = new CombatContentHash(
                new LastingEffectModules(combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>()),
                actionInputRuleModulesDependency: _testComposition.Get<ActionInputRuleModules>(),
                actionTriggerModulesDependency: _testComposition.Get<ActionTriggerModules>(),
                combatEffectModulesDependency: _testComposition.Get<CombatEffectModules>(),
                combatTargetingModulesDependency: _testComposition.Get<CombatTargetingModules>()
            );
            _catalogValidator = new CombatCatalogValidator(
                new CombatDefinitionsValidator(
                    new LastingEffectsValidator(new LastingEffectModules(combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>())),
                    combatActionValidatorDependency: _testComposition.Get<CombatActionValidator>(),
                    combatEffectsValidatorDependency: _testComposition.Get<CombatEffectsValidator>(),
                    combatTargetLimitValidatorDependency: _testComposition.Get<CombatTargetLimitValidator>()
                ),
                combatActionValidatorDependency: _testComposition.Get<CombatActionValidator>(),
                combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>(),
                combatRuntimeCapacityValidatorDependency: _testComposition.Get<CombatRuntimeCapacityValidator>(),
                combatStatusCycleValidatorDependency: _testComposition.Get<CombatStatusCycleValidator>(),
                combatWeaponValidatorDependency: _testComposition.Get<CombatWeaponValidator>()
            );
        }

        [Test]
        public void Catalog_ExistsAndPassesValidation()
        {
            CombatCatalog catalog = _contentFinder.LoadGameplayAssets().CombatCatalog;

            Assert.That(catalog, Is.Not.Null, "GameplayAssets has no combat catalog");

            List<string> errors = new List<string>();

            Assert.That(_catalogValidator.TryValidate(catalog.Definitions, catalog.Aim, errors), Is.True, string.Join("; ", errors));
        }

        [Test]
        public void Catalog_HashIsStable()
        {
            CombatCatalog catalog = _contentFinder.LoadGameplayAssets().CombatCatalog;

            Assert.That(catalog, Is.Not.Null, "GameplayAssets has no combat catalog");
            Assert.That(_contentHash.Compute(catalog.Definitions, catalog.Aim), Is.Not.EqualTo(0UL));
        }
    }
}
