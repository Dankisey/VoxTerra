using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net.Bridges;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class VisibleActionDefinitionFinderTests
    {
        private const ushort MELEE_ID = 41;
        private const ushort BOW_ID = 73;
        private const ushort MISSING_WEAPON_ID = 99;
        private const ushort EMPTY_MELEE_ID = 42;
        private const ushort EMPTY_BOW_ID = 74;
        private const ushort FIRST_ACTION_ID = 101;
        private const ushort NEXT_ACTION_ID = 102;
        private const ushort SHOT_ACTION_ID = 103;
        private const ushort DECOY_ACTION_ID = 104;
        private const ushort FIRST_ABILITY_ID = 21;
        private const ushort SECOND_ABILITY_ID = 22;

        private readonly List<Object> _owned = new List<Object>();
        private CombatCatalog _catalog;
        private CombatActionDefinition _firstStrike;
        private CombatActionDefinition _nextStrike;
        private CombatActionDefinition _shot;
        private AbilityDefinition _firstAbility;
        private AbilityDefinition _secondAbility;

        [SetUp]
        public void SetUp()
        {
            _firstStrike = Own(CombatActionDefinition.Create(FIRST_ACTION_ID));
            _nextStrike = Own(CombatActionDefinition.Create(NEXT_ACTION_ID));
            _shot = Own(CombatActionDefinition.Create(SHOT_ACTION_ID));
            CombatActionDefinition decoy = Own(CombatActionDefinition.Create(DECOY_ACTION_ID));
            _firstAbility = Own(AbilityDefinition.Create(FIRST_ABILITY_ID, new SelfCombatTargetingData()));
            _secondAbility = Own(AbilityDefinition.Create(SECOND_ABILITY_ID, new SelfCombatTargetingData()));
            WeaponDefinition[] weapons =
            {
                Own(MeleeWeaponDefinition.Create(1, new ComboStrike(decoy, 0))),
                Own(BowWeaponDefinition.Create(2, decoy)),
                Own(MeleeWeaponDefinition.Create(MELEE_ID, new ComboStrike(_firstStrike, 0), null, new ComboStrike(_nextStrike, 0))),
                Own(BowWeaponDefinition.Create(BOW_ID, _shot)),
                Own(MeleeWeaponDefinition.Create(EMPTY_MELEE_ID, new ComboStrike(null, 0))),
                Own(BowWeaponDefinition.Create(EMPTY_BOW_ID, null))
            };
            _catalog = Own(ScriptableObject.CreateInstance<CombatCatalog>());
            _catalog.ApplyDefinitionsForAuthoring(new CombatCatalogData(
                abilities: new[] { _firstAbility, _secondAbility },
                statuses: null,
                stats: null,
                damageTypes: null,
                weapons: weapons,
                projectiles: null
            ));
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = _owned.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(_owned[index]);

            _owned.Clear();
        }

        [Test]
        public void TheSelectedWeaponSuppliesItsOwnComboAndShotInsteadOfTheStartingWeapon()
        {
            AssertLookup(_catalog, MELEE_ID, default, CombatActionId.Katana, 0, _firstStrike);
            AssertLookup(_catalog, MELEE_ID, default, CombatActionId.Katana, 2, _nextStrike);
            AssertLookup(_catalog, BOW_ID, default, CombatActionId.Bow, byte.MaxValue, _shot);
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(byte.MaxValue)]
        public void AComboHoleOrAnIndexOutsideTheComboReturnsNoDefinition(byte comboIndex)
        {
            AssertLookup(_catalog, MELEE_ID, default, CombatActionId.Katana, comboIndex, null);
        }

        [TestCase(CombatActionId.Katana)]
        [TestCase(CombatActionId.Bow)]
        public void WeaponActionsRequireTheMatchingWeaponFamilyAndAnExistingCatalogEntry(CombatActionId kind)
        {
            ushort wrongFamily = kind == CombatActionId.Katana ? BOW_ID : MELEE_ID;
            ushort rightFamily = kind == CombatActionId.Katana ? MELEE_ID : BOW_ID;

            AssertLookup(_catalog, wrongFamily, default, kind, 0, null);
            AssertLookup(_catalog, MISSING_WEAPON_ID, default, kind, 0, null);
            AssertLookup(null, rightFamily, default, kind, 0, null);
        }

        [Test]
        public void AWeaponWithAMissingStrikeActionOrShotReturnsNoDefinition()
        {
            AssertLookup(_catalog, EMPTY_MELEE_ID, default, CombatActionId.Katana, 0, null);
            AssertLookup(_catalog, EMPTY_BOW_ID, default, CombatActionId.Bow, 0, null);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AbilityLookupUsesTheSuppliedSlotsAndChangesImmediatelyAfterASwap(bool withoutCatalog)
        {
            CombatCatalog catalog = withoutCatalog ? null : _catalog;
            AbilitySlots before = new AbilitySlots(_secondAbility, null, _firstAbility);
            AbilitySlots after = new AbilitySlots(_firstAbility, null, _secondAbility);

            AssertLookup(catalog, MISSING_WEAPON_ID, before, CombatActionId.Ability, 0, _secondAbility);
            AssertLookup(catalog, MISSING_WEAPON_ID, before, CombatActionId.Ability, 2, _firstAbility);
            AssertLookup(catalog, MISSING_WEAPON_ID, after, CombatActionId.Ability, 0, _firstAbility);
            AssertLookup(catalog, MISSING_WEAPON_ID, after, CombatActionId.Ability, 2, _secondAbility);
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(byte.MaxValue)]
        public void AnEmptyOrInvalidAbilitySlotDoesNotFallBackToTheCatalog(byte slot)
        {
            AbilitySlots abilities = new AbilitySlots(_secondAbility, null, _firstAbility);

            AssertLookup(_catalog, BOW_ID, abilities, CombatActionId.Ability, slot, null);
        }

        [TestCase(CombatActionId.None)]
        [TestCase(CombatActionId.Dodge)]
        [TestCase(CombatActionId.CreatureAttack)]
        [TestCase((CombatActionId)ushort.MaxValue)]
        public void OtherActionKindsHaveNoPlayerActionDefinition(CombatActionId kind)
        {
            AbilitySlots abilities = new AbilitySlots(_firstAbility, _secondAbility, _firstAbility);

            AssertLookup(_catalog, MELEE_ID, abilities, kind, 0, null);
        }

        private T Own<T>(T item) where T : Object
        {
            _owned.Add(item);

            return item;
        }

        private static void AssertLookup(
            CombatCatalog catalog,
            ushort weaponId,
            AbilitySlots abilities,
            CombatActionId kind,
            byte comboIndex,
            CombatActionDefinition expected
        )
        {
            VisibleCombatAction action = new VisibleCombatAction((ushort)kind, comboIndex, 0u, 0u, false);
            bool hasDefinition = VisibleActionDefinitionFinder.TryFind(catalog, weaponId, abilities, action, out CombatActionDefinition actual);

            Assert.That(hasDefinition, Is.EqualTo(expected != null));

            if (expected == null)
                Assert.That(actual, Is.Null);
            else
                Assert.That(actual, Is.SameAs(expected));
        }
    }
}
