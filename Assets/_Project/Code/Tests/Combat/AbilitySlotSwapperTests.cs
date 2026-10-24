using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class AbilitySlotSwapperTests
    {
        private const ushort DOUBLE_CHARGE_ID = 1;
        private const ushort SINGLE_CHARGE_ID = 2;
        private const ushort INSTANT_ID = 3;
        private const ushort EMPTY_ID = 0;
        private const int DOUBLE_CHARGE_COOLDOWN_TICKS = 90;
        private const int SINGLE_CHARGE_COOLDOWN_TICKS = 60;
        private const int NO_COOLDOWN_TICKS = 0;
        private const int TWO_CHARGES = 2;
        private const int ONE_CHARGE = 1;
        private const uint SWAP_TICK = 100u;
        private const uint RUNNING_COOLDOWN_READY_AT_TICK = 130u;
        private const uint IDLE_RECHARGE = 0u;
        private const uint COMBAT_MODE_UNTIL_TICK = 150u;

        private GameContext _game;
        private AbilityDefinition _doubleCharge;
        private AbilityDefinition _singleCharge;
        private AbilityDefinition _instant;
        private readonly AbilityDefinition.AbilityDefinitionCreator _abilityDefinitionCreator;
        private readonly AbilityRules _abilityRules;
        private readonly AbilitySlotSwapper _abilitySlotSwapper;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public AbilitySlotSwapperTests()
        {
            _abilityDefinitionCreator = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>();
            _abilityRules = _testComposition.Get<AbilityRules>();
            _abilitySlotSwapper = _testComposition.Get<AbilitySlotSwapper>();
        }

        [SetUp]
        public void SetUp()
        {
            _game = new Contexts().game;

            _doubleCharge = _abilityDefinitionCreator.Create(DOUBLE_CHARGE_ID, new SelfCombatTargetingData())
                .WithCooldownTicks(DOUBLE_CHARGE_COOLDOWN_TICKS)
                .WithMaxCharges(TWO_CHARGES);

            _singleCharge = _abilityDefinitionCreator.Create(SINGLE_CHARGE_ID, new SelfCombatTargetingData())
                .WithCooldownTicks(SINGLE_CHARGE_COOLDOWN_TICKS)
                .WithMaxCharges(ONE_CHARGE);

            _instant = _abilityDefinitionCreator.Create(INSTANT_ID, new SelfCombatTargetingData())
                .WithCooldownTicks(NO_COOLDOWN_TICKS)
                .WithMaxCharges(ONE_CHARGE);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_doubleCharge);
            Object.DestroyImmediate(_singleCharge);
            Object.DestroyImmediate(_instant);
        }

        [Test]
        public void Swap_GivesTheNewAbilityNoCharges()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(TWO_CHARGES, IDLE_RECHARGE);
            _abilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, _singleCharge, SWAP_TICK);
            PlayerSimulationState state = RechargedAt(player, SWAP_TICK);

            Assert.That(player.abilityLoadout.AbilityOneId, Is.EqualTo(SINGLE_CHARGE_ID));
            Assert.That(state.Abilities.SlotOneCharges, Is.EqualTo(0));
        }

        [Test]
        public void Swap_LeavesOtherSlotsAsTheyWere()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(TWO_CHARGES, IDLE_RECHARGE);
            _abilitySlotSwapper.PutInSlot(player, AbilityRules.SECOND_SLOT, _singleCharge, SWAP_TICK);

            Assert.That(player.abilityLoadout.AbilityOneId, Is.EqualTo(DOUBLE_CHARGE_ID));
            Assert.That(player.abilityCharges.AbilityOne, Is.EqualTo(TWO_CHARGES));
            Assert.That(player.abilityCooldowns.AbilityOneReadyAtTick, Is.EqualTo(IDLE_RECHARGE));
            Assert.That(player.abilityLoadout.AbilityTwoId, Is.EqualTo(SINGLE_CHARGE_ID));
        }

        [Test]
        public void Swap_DuringRunningCooldown_KeepsItAndTheFirstChargeComesWithIt()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(ONE_CHARGE, RUNNING_COOLDOWN_READY_AT_TICK);
            _abilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, _singleCharge, SWAP_TICK);

            Assert.That(player.abilityCooldowns.AbilityOneReadyAtTick, Is.EqualTo(RUNNING_COOLDOWN_READY_AT_TICK));
            Assert.That(RechargedAt(player, RUNNING_COOLDOWN_READY_AT_TICK - 1u).Abilities.SlotOneCharges, Is.EqualTo(0));
            Assert.That(RechargedAt(player, RUNNING_COOLDOWN_READY_AT_TICK).Abilities.SlotOneCharges, Is.EqualTo(ONE_CHARGE));
        }

        [Test]
        public void Swap_FromAFullAbility_StartsTheNewCooldownAtTheSwapTick()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(TWO_CHARGES, IDLE_RECHARGE);
            uint readyAtTick = SWAP_TICK + (uint)SINGLE_CHARGE_COOLDOWN_TICKS;
            _abilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, _singleCharge, SWAP_TICK);

            Assert.That(player.abilityCooldowns.AbilityOneReadyAtTick, Is.EqualTo(readyAtTick));
            Assert.That(RechargedAt(player, readyAtTick - 1u).Abilities.SlotOneCharges, Is.EqualTo(0));
            Assert.That(RechargedAt(player, readyAtTick).Abilities.SlotOneCharges, Is.EqualTo(ONE_CHARGE));
        }

        [Test]
        public void Swap_ToAnAbilityWithoutCooldown_IsReadyOnTheNextTick()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(TWO_CHARGES, IDLE_RECHARGE);
            _abilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, _instant, SWAP_TICK);

            Assert.That(RechargedAt(player, SWAP_TICK + 1u).Abilities.SlotOneCharges, Is.EqualTo(ONE_CHARGE));
        }

        [Test]
        public void Swap_ToAnEmptySlot_LeavesNoChargesAndKeepsTheCooldown()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(ONE_CHARGE, RUNNING_COOLDOWN_READY_AT_TICK);
            _abilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, null, SWAP_TICK);

            Assert.That(player.abilityLoadout.AbilityOneId, Is.EqualTo(EMPTY_ID));
            Assert.That(player.abilityCharges.AbilityOne, Is.EqualTo(0));
            Assert.That(player.abilityCooldowns.AbilityOneReadyAtTick, Is.EqualTo(RUNNING_COOLDOWN_READY_AT_TICK));
        }

        [Test]
        public void Swap_FromAnEmptySlot_StillWaitsForTheCooldownLeftBeforeIt()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(ONE_CHARGE, RUNNING_COOLDOWN_READY_AT_TICK);
            _abilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, null, SWAP_TICK);
            _abilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, _singleCharge, SWAP_TICK + 1u);

            Assert.That(player.abilityCharges.AbilityOne, Is.EqualTo(0));
            Assert.That(player.abilityCooldowns.AbilityOneReadyAtTick, Is.EqualTo(RUNNING_COOLDOWN_READY_AT_TICK));
        }

        [Test]
        public void Swap_InCombatMode_IsNotAllowed()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(TWO_CHARGES, IDLE_RECHARGE);
            player.ReplaceCombatModeUntilTick(COMBAT_MODE_UNTIL_TICK);

            Assert.That(_abilitySlotSwapper.CanSwap(player, SWAP_TICK), Is.False);
        }

        [Test]
        public void Swap_AfterCombatModeEnds_IsAllowed()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(TWO_CHARGES, IDLE_RECHARGE);
            player.ReplaceCombatModeUntilTick(COMBAT_MODE_UNTIL_TICK);

            Assert.That(_abilitySlotSwapper.CanSwap(player, COMBAT_MODE_UNTIL_TICK), Is.True);
        }

        private GameEntity PlayerWithDoubleChargeInFirstSlot(int charges, uint readyAtTick)
        {
            GameEntity player = _game.CreateEntity();

            player.AddAbilityLoadout(DOUBLE_CHARGE_ID, EMPTY_ID, EMPTY_ID);
            player.AddAbilityCharges((byte)charges, 0, 0);
            player.AddAbilityCooldowns(readyAtTick, IDLE_RECHARGE, IDLE_RECHARGE);
            player.AddCombatModeUntilTick(0u);

            return player;
        }

        private PlayerSimulationState RechargedAt(GameEntity player, uint tick)
        {
            PlayerSimulationState state = new PlayerSimulationState
            {
                Abilities = { SlotOneCharges = player.abilityCharges.AbilityOne, SlotTwoCharges = player.abilityCharges.AbilityTwo, SlotThreeCharges = player.abilityCharges.AbilityThree, SlotOneReadyAtTick = player.abilityCooldowns.AbilityOneReadyAtTick, SlotTwoReadyAtTick = player.abilityCooldowns.AbilityTwoReadyAtTick, SlotThreeReadyAtTick = player.abilityCooldowns.AbilityThreeReadyAtTick },
            };

            AbilitySlots slots = new AbilitySlots(
                DefinitionWith(player.abilityLoadout.AbilityOneId),
                DefinitionWith(player.abilityLoadout.AbilityTwoId),
                DefinitionWith(player.abilityLoadout.AbilityThreeId)
            );

            return _abilityRules.Recharge(state, slots, tick);
        }

        private AbilityDefinition DefinitionWith(ushort id)
        {
            return id switch
            {
                DOUBLE_CHARGE_ID => _doubleCharge,

                SINGLE_CHARGE_ID => _singleCharge,

                INSTANT_ID => _instant,

                _ => null
            };
        }
    }
}
