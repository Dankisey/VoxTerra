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

        [Test]
        public void FindMotion_TakesAbilityFromSlotAndLengthFromItsDefinition()
        {
            AbilityDefinition ability = SecondAbility();
            CombatCatalog combat = CatalogWith(Katana());
            ActionPresentationCatalog presentation = PresentationWithAbilityMotion(ability);

            bool resolved = ActionMotionFinder.TryFindStrikeTrack(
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

            bool resolved = ActionMotionFinder.TryFindStrikeTrack(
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
            Assert.That(
                ActionMotionFinder.FinalPhaseOf((ushort)CombatActionId.Ability),
                Is.EqualTo(CombatActionPhase.Recovery)
            );
            Assert.That(
                ActionMotionFinder.FinalPhaseOf((ushort)CombatActionId.Katana),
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
                ActionMotionFinder.TryFindStrikeTrack(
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

        private static VisibleCombatAction Ability(byte slot)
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

        private static AbilitySlots Loadout(AbilityDefinition drawn)
        {
            return new AbilitySlots(FirstAbility(), drawn, null);
        }

        private static AbilityDefinition FirstAbility()
        {
            return AbilityDefinition.Create(1, new SelfCombatTargetingData());
        }

        private static AbilityDefinition SecondAbility()
        {
            return AbilityDefinition.Create(SECOND_ABILITY_ID, new SelfCombatTargetingData())
                .WithCooldownTicks(0)
                .WithMaxCharges(1)
                .WithWindupTicks(ABILITY_WINDUP_TICKS)
                .WithActiveTicks(ABILITY_ACTIVE_TICKS)
                .WithRecoveryTicks(ABILITY_RECOVERY_TICKS);
        }

        private static ActionPresentationCatalog PresentationWithAbilityMotion(AbilityDefinition ability)
        {
            PosePartKey from = PosePartKey.At(new Vector3(-0.35f, 0.82f, 0.52f)).WithWeapon(Vector3.down, 0f);
            PosePartKey to = PosePartKey.At(new Vector3(0.3f, 1.1f, 0.6f)).WithWeapon(Vector3.forward, 0f);
            PoseTrackPhase phase = PoseTrackPhase.Create("Swing", PosePartMotion.Between(PosePart.WeaponHand, from, to));

            ActionPresentationCatalog catalog = ScriptableObject.CreateInstance<ActionPresentationCatalog>();

            catalog.ApplyForAuthoring(new[]
            {
                ActionPresentation.Create(ability, StrikeAnimation.Create(PoseTrack.Create(phase, phase, phase, phase)))
            });

            return catalog;
        }

        private static VisibleCombatAction Strike(byte comboIndex)
        {
            return new VisibleCombatAction((ushort)CombatActionId.Katana, comboIndex, 1u, 0u, false);
        }

        private static MeleeWeaponDefinition Katana()
        {
            CombatActionDefinition strike = CombatActionDefinition.Create(STRIKE_ID)
                .WithWindupTicks(WINDUP_TICKS)
                .WithActiveTicks(ACTIVE_TICKS)
                .WithRecoveryTicks(RECOVERY_TICKS)
                .WithFinishTicks(NO_FINISH_TICKS);

            return MeleeWeaponDefinition.Create(KATANA_WEAPON_ID, new ComboStrike(strike, NO_FINISH_TICKS));
        }

        private static CombatCatalog CatalogWith(MeleeWeaponDefinition katana)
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
