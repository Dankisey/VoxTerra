using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>
    /// Заряды и откат лежат по слоту, а не по способности. Смена способности в слоте раньше
    /// меняла один номер, и новая получала чужой запас: две штуки при своём максимуме в одну.
    /// </summary>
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

        [SetUp]
        public void SetUp()
        {
            _game = new Contexts().game;

            _doubleCharge = AbilityDefinition.Create(DOUBLE_CHARGE_ID, new SelfCombatTargetingData())
                .WithCooldownTicks(DOUBLE_CHARGE_COOLDOWN_TICKS)
                .WithMaxCharges(TWO_CHARGES);

            _singleCharge = AbilityDefinition.Create(SINGLE_CHARGE_ID, new SelfCombatTargetingData())
                .WithCooldownTicks(SINGLE_CHARGE_COOLDOWN_TICKS)
                .WithMaxCharges(ONE_CHARGE);

            _instant = AbilityDefinition.Create(INSTANT_ID, new SelfCombatTargetingData())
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

        /// <remarks>
        /// Та самая дыра: восстановление доливает заряды снизу и не обрезает сверху, поэтому
        /// оставленные в слоте две штуки доживали у способности с максимумом в одну.
        /// </remarks>
        [Test]
        public void Swap_GivesTheNewAbilityNoCharges()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(TWO_CHARGES, IDLE_RECHARGE);

            AbilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, _singleCharge, SWAP_TICK);
            PlayerSimulationState state = RechargedAt(player, SWAP_TICK);

            Assert.That(player.abilityLoadout.AbilityOneId, Is.EqualTo(SINGLE_CHARGE_ID));
            Assert.That(state.AbilityOneCharges, Is.EqualTo(0));
        }

        [Test]
        public void Swap_LeavesOtherSlotsAsTheyWere()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(TWO_CHARGES, IDLE_RECHARGE);

            AbilitySlotSwapper.PutInSlot(player, AbilityRules.SECOND_SLOT, _singleCharge, SWAP_TICK);

            Assert.That(player.abilityLoadout.AbilityOneId, Is.EqualTo(DOUBLE_CHARGE_ID));
            Assert.That(player.abilityCharges.AbilityOne, Is.EqualTo(TWO_CHARGES));
            Assert.That(player.abilityCooldowns.AbilityOneReadyAtTick, Is.EqualTo(IDLE_RECHARGE));
            Assert.That(player.abilityLoadout.AbilityTwoId, Is.EqualTo(SINGLE_CHARGE_ID));
        }

        /// <remarks>Иначе перестановка слотов стала бы способом обнулить откат.</remarks>
        [Test]
        public void Swap_DuringRunningCooldown_KeepsItAndTheFirstChargeComesWithIt()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(ONE_CHARGE, RUNNING_COOLDOWN_READY_AT_TICK);

            AbilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, _singleCharge, SWAP_TICK);

            Assert.That(player.abilityCooldowns.AbilityOneReadyAtTick, Is.EqualTo(RUNNING_COOLDOWN_READY_AT_TICK));
            Assert.That(RechargedAt(player, RUNNING_COOLDOWN_READY_AT_TICK - 1u).AbilityOneCharges, Is.EqualTo(0));
            Assert.That(RechargedAt(player, RUNNING_COOLDOWN_READY_AT_TICK).AbilityOneCharges, Is.EqualTo(ONE_CHARGE));
        }

        /// <remarks>То же правило, что у траты из полного запаса: простаивающий откат заводится от тика.</remarks>
        [Test]
        public void Swap_FromAFullAbility_StartsTheNewCooldownAtTheSwapTick()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(TWO_CHARGES, IDLE_RECHARGE);
            uint readyAtTick = SWAP_TICK + (uint)SINGLE_CHARGE_COOLDOWN_TICKS;

            AbilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, _singleCharge, SWAP_TICK);

            Assert.That(player.abilityCooldowns.AbilityOneReadyAtTick, Is.EqualTo(readyAtTick));
            Assert.That(RechargedAt(player, readyAtTick - 1u).AbilityOneCharges, Is.EqualTo(0));
            Assert.That(RechargedAt(player, readyAtTick).AbilityOneCharges, Is.EqualTo(ONE_CHARGE));
        }

        [Test]
        public void Swap_ToAnAbilityWithoutCooldown_IsReadyOnTheNextTick()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(TWO_CHARGES, IDLE_RECHARGE);

            AbilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, _instant, SWAP_TICK);

            Assert.That(RechargedAt(player, SWAP_TICK + 1u).AbilityOneCharges, Is.EqualTo(ONE_CHARGE));
        }

        [Test]
        public void Swap_ToAnEmptySlot_LeavesNoChargesAndKeepsTheCooldown()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(ONE_CHARGE, RUNNING_COOLDOWN_READY_AT_TICK);

            AbilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, null, SWAP_TICK);

            Assert.That(player.abilityLoadout.AbilityOneId, Is.EqualTo(EMPTY_ID));
            Assert.That(player.abilityCharges.AbilityOne, Is.EqualTo(0));
            Assert.That(player.abilityCooldowns.AbilityOneReadyAtTick, Is.EqualTo(RUNNING_COOLDOWN_READY_AT_TICK));
        }

        /// <remarks>
        /// Из пустого слота новая способность тоже приходит без зарядов, а откат, оставшийся
        /// от способности до пустого, по-прежнему в силе.
        /// </remarks>
        [Test]
        public void Swap_FromAnEmptySlot_StillWaitsForTheCooldownLeftBeforeIt()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(ONE_CHARGE, RUNNING_COOLDOWN_READY_AT_TICK);

            AbilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, null, SWAP_TICK);
            AbilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, _singleCharge, SWAP_TICK + 1u);

            Assert.That(player.abilityCharges.AbilityOne, Is.EqualTo(0));
            Assert.That(player.abilityCooldowns.AbilityOneReadyAtTick, Is.EqualTo(RUNNING_COOLDOWN_READY_AT_TICK));
        }

        [Test]
        public void Swap_InCombatMode_IsNotAllowed()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(TWO_CHARGES, IDLE_RECHARGE);
            player.ReplaceCombatModeUntilTick(COMBAT_MODE_UNTIL_TICK);

            Assert.That(AbilitySlotSwapper.CanSwap(player, SWAP_TICK), Is.False);
        }

        [Test]
        public void Swap_AfterCombatModeEnds_IsAllowed()
        {
            GameEntity player = PlayerWithDoubleChargeInFirstSlot(TWO_CHARGES, IDLE_RECHARGE);
            player.ReplaceCombatModeUntilTick(COMBAT_MODE_UNTIL_TICK);

            Assert.That(AbilitySlotSwapper.CanSwap(player, COMBAT_MODE_UNTIL_TICK), Is.True);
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

        /// <summary>Заряды и сроки игрока после восстановления того же шага, что у владельца и сервера.</summary>
        private PlayerSimulationState RechargedAt(GameEntity player, uint tick)
        {
            PlayerSimulationState state = new PlayerSimulationState
            {
                AbilityOneCharges = player.abilityCharges.AbilityOne,
                AbilityTwoCharges = player.abilityCharges.AbilityTwo,
                AbilityThreeCharges = player.abilityCharges.AbilityThree,
                AbilityOneReadyAtTick = player.abilityCooldowns.AbilityOneReadyAtTick,
                AbilityTwoReadyAtTick = player.abilityCooldowns.AbilityTwoReadyAtTick,
                AbilityThreeReadyAtTick = player.abilityCooldowns.AbilityThreeReadyAtTick
            };

            AbilitySlots slots = new AbilitySlots(
                DefinitionWith(player.abilityLoadout.AbilityOneId),
                DefinitionWith(player.abilityLoadout.AbilityTwoId),
                DefinitionWith(player.abilityLoadout.AbilityThreeId)
            );

            return AbilityRules.Recharge(state, slots, tick);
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
