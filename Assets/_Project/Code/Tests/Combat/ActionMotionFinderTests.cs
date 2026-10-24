using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net.Bridges;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ActionMotionFinderTests
    {
        private const ushort KATANA_WEAPON_ID = 1;
        private const int WINDUP_TICKS = 4;
        private const int ACTIVE_TICKS = 2;
        private const int RECOVERY_TICKS = 6;
        private const int NO_FINISH_TICKS = 0;
        private const ushort STRIKE_ID = 101;

        private const ushort SECOND_ABILITY_ID = 20;
        private const ushort SECOND_ABILITY_ANIMATION_ID = 9;
        private const int ABILITY_WINDUP_TICKS = 5;
        private const int ABILITY_ACTIVE_TICKS = 3;
        private const int ABILITY_RECOVERY_TICKS = 11;
        private readonly ActionMotionFinder _actionMotionFinder;
        private readonly ActionPoseTiming _actionPoseTiming;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ActionMotionFinderTests()
        {
            _actionMotionFinder = _testComposition.Get<ActionMotionFinder>();
            _actionPoseTiming = _testComposition.Get<ActionPoseTiming>();
        }

        [Test]
        public void FindMotion_TakesAbilityFromSlotAndLengthFromItsDefinition()
        {
            AbilityDefinition ability = SecondAbility();
            CombatCatalog combat = CatalogWith(Katana());
            ActionPresentationCatalog presentation = PresentationWithAbilityMotion(ability);

            bool resolved = _actionMotionFinder.TryFindStrikeTrack(
                combat,
                presentation,
                KATANA_WEAPON_ID,
                Loadout(ability),
                Ability(1),
                out PoseTrack track,
                out int phaseDurationTicks
            );

            Assert.That(resolved, Is.True);
            Assert.That(track, Is.Not.Null);
            Assert.That(phaseDurationTicks, Is.EqualTo(ABILITY_WINDUP_TICKS));
        }

        [Test]
        public void FindMotion_FollowsPlayerSlotsRatherThanCatalogOrder()
        {
            AbilityDefinition ability = SecondAbility();
            CombatCatalog combat = CatalogWith(Katana());
            ActionPresentationCatalog presentation = PresentationWithAbilityMotion(ability);
            AbilitySlots swapped = new AbilitySlots(ability, FirstAbility(), null);

            bool resolved = _actionMotionFinder.TryFindStrikeTrack(
                combat,
                presentation,
                KATANA_WEAPON_ID,
                swapped,
                Ability(0),
                out PoseTrack _,
                out int phaseDurationTicks
            );

            Assert.That(resolved, Is.True);
            Assert.That(phaseDurationTicks, Is.EqualTo(ABILITY_WINDUP_TICKS));
        }

        [Test]
        public void FinalPhase_IsRecoveryForAbilityAndFinishForStrike()
        {
            Assert.That(_actionPoseTiming.FinalPhaseOf((ushort)CombatActionId.Ability),
                Is.EqualTo(CombatActionPhase.Recovery)
            );
            Assert.That(_actionPoseTiming.FinalPhaseOf((ushort)CombatActionId.Katana),
                Is.EqualTo(CombatActionPhase.Finish)
            );
        }

        [Test]
        public void FindMotion_RefusesEmptyAbilitySlot()
        {
            AbilityDefinition ability = SecondAbility();
            CombatCatalog combat = CatalogWith(Katana());
            ActionPresentationCatalog presentation = PresentationWithAbilityMotion(ability);

            Assert.That(
                _actionMotionFinder.TryFindStrikeTrack(
                    combat,
                    presentation,
                    KATANA_WEAPON_ID,
                    Loadout(ability),
                    Ability(2),
                    out PoseTrack _,
                    out int _
                ),
                Is.False
            );
        }

        private VisibleCombatAction Ability(byte slot)
        {
            return new VisibleCombatAction(
                (ushort)CombatActionId.Ability,
                slot,
                1u,
                0u,
                false,
                (byte)CombatActionPhase.Windup
            );
        }

        private AbilitySlots Loadout(AbilityDefinition drawn)
        {
            return new AbilitySlots(FirstAbility(), drawn, null);
        }

        private AbilityDefinition FirstAbility()
        {
            return _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(1, new SelfCombatTargetingData());
        }

        private AbilityDefinition SecondAbility()
        {
            return _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(SECOND_ABILITY_ID, new SelfCombatTargetingData())
                .WithCooldownTicks(0)
                .WithMaxCharges(1)
                .WithWindupTicks(ABILITY_WINDUP_TICKS)
                .WithActiveTicks(ABILITY_ACTIVE_TICKS)
                .WithRecoveryTicks(ABILITY_RECOVERY_TICKS);
        }

        private ActionPresentationCatalog PresentationWithAbilityMotion(AbilityDefinition ability)
        {
            PosePartKey from = new PosePartKey(new Vector3(-0.35f, 0.82f, 0.52f)).WithWeapon(Vector3.down, 0f);
            PosePartKey to = new PosePartKey(new Vector3(0.3f, 1.1f, 0.6f)).WithWeapon(Vector3.forward, 0f);
            PoseTrackPhase phase = new PoseTrackPhase("Swing", new PosePartMotion(PosePart.WeaponHand, from, to));

            ActionPresentationCatalog catalog = ScriptableObject.CreateInstance<ActionPresentationCatalog>();

            catalog.ApplyForAuthoring(new[]
            { new ActionPresentation(
                    ability,
                    _testComposition.Get<StrikeAnimationFactory>().Create(_testComposition.Get<PoseTrackFactory>().Create(phase, phase, phase, phase)))
            });

            return catalog;
        }

        private VisibleCombatAction Strike(byte comboIndex)
        {
            return new VisibleCombatAction((ushort)CombatActionId.Katana, comboIndex, 1u, 0u, false);
        }

        private MeleeWeaponDefinition Katana()
        {
            CombatActionDefinition strike = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>().Create(STRIKE_ID)
                .WithWindupTicks(WINDUP_TICKS)
                .WithActiveTicks(ACTIVE_TICKS)
                .WithRecoveryTicks(RECOVERY_TICKS)
                .WithFinishTicks(NO_FINISH_TICKS);

            return _testComposition.Get<MeleeWeaponDefinition.MeleeWeaponDefinitionCreator>().Create(KATANA_WEAPON_ID, new ComboStrike(strike, NO_FINISH_TICKS));
        }

        private CombatCatalog CatalogWith(MeleeWeaponDefinition katana)
        {
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();

            catalog.ApplyDefinitionsForAuthoring(new CombatCatalogData(
                null,
                null,
                null,
                null,
                new List<WeaponDefinition> { katana },
                null
            ));

            return catalog;
        }

    }
}
