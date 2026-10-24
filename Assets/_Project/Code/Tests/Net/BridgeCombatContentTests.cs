using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class BridgeCombatContentTests
    {
        private const ushort FIRST_ABILITY_ID = 1;
        private const ushort NEW_ABILITY_ID = 2;
        private const byte FIRST_ABILITY_CHARGES = 2;
        private const int FIRST_COOLDOWN_TICKS = 9;
        private const int NEW_COOLDOWN_TICKS = 7;
        private const uint SWAP_TICK = 100u;
        private const float MOVE_SPEED = 6f;
        private const float JUMP_SPEED = 9f;

        private CombatCatalog _catalog;
        private AbilityDefinition _firstAbility;
        private AbilityDefinition _newAbility;
        private readonly AbilityDefinition.AbilityDefinitionCreator _abilityDefinitionCreator;
        private readonly AbilitySlotSwapper _abilitySlotSwapper;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public BridgeCombatContentTests()
        {
            _abilityDefinitionCreator = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>();
            _abilitySlotSwapper = _testComposition.Get<AbilitySlotSwapper>();
        }

        [SetUp]
        public void SetUp()
        {
            _firstAbility = _abilityDefinitionCreator.Create(FIRST_ABILITY_ID, new SelfCombatTargetingData())
                .WithMaxCharges(FIRST_ABILITY_CHARGES)
                .WithCooldownTicks(FIRST_COOLDOWN_TICKS);
            _newAbility = _abilityDefinitionCreator.Create(NEW_ABILITY_ID, new SelfCombatTargetingData())
                .WithCooldownTicks(NEW_COOLDOWN_TICKS);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(new CombatCatalogData(
                abilities: new[] { _firstAbility, _newAbility },
                statuses: null,
                stats: null,
                damageTypes: null,
                weapons: null,
                projectiles: null
            ));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_firstAbility);
            Object.DestroyImmediate(_newAbility);
        }

        [Test]
        public void CreatePlayerContent_AfterSlotSwapStartsNewAbilityAtItsCooldown()
        {
            using MovementTestWorld world = new MovementTestWorld();
            GameEntity player = new Contexts().game.CreateEntity();
            player.AddAbilityLoadout(FIRST_ABILITY_ID, 0, 0);
            player.AddAbilityCharges(FIRST_ABILITY_CHARGES, 0, 0);
            player.AddAbilityCooldowns(0u, 0u, 0u);
            BridgeCombatContent bridgeContent = new BridgeCombatContent(_catalog);

            PlayerCombatContent originalContent = bridgeContent.CreatePlayerContent(player, null);
            PlayerSimulationState original = Step(world, player, SWAP_TICK, originalContent);
            Assert.That(original.Combat.Action.DefinitionId, Is.EqualTo(FIRST_ABILITY_ID));
            _abilitySlotSwapper.PutInSlot(player, AbilityRules.FIRST_SLOT, _newAbility, SWAP_TICK);
            uint readyAtTick = SWAP_TICK + (uint)NEW_COOLDOWN_TICKS;
            PlayerCombatContent currentContent = bridgeContent.CreatePlayerContent(player, null);

            PlayerSimulationState waiting = Step(world, player, readyAtTick - 1u, currentContent);
            Assert.That(waiting.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(waiting.Abilities.SlotOneCharges, Is.EqualTo(0));

            PlayerSimulationState started = Step(world, player, readyAtTick, currentContent);
            Assert.That(started.Combat.Action.DefinitionId, Is.EqualTo(NEW_ABILITY_ID));
            Assert.That(started.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Ability));
            Assert.That(started.Abilities.SlotOneCharges, Is.EqualTo(0));
            Assert.That(started.Abilities.SlotOneReadyAtTick, Is.EqualTo(readyAtTick + (uint)NEW_COOLDOWN_TICKS));
        }

        private PlayerSimulationState Step(
            MovementTestWorld world,
            GameEntity player,
            uint tick,
            PlayerCombatContent combatContent
        )
        {
            PlayerSimulationState state = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new GroundPositionFinder().At(0.5f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                Stamina = { Current = combatContent.Dodge.StaminaMax },
                Abilities = { SlotOneCharges = player.abilityCharges.AbilityOne, SlotOneReadyAtTick = player.abilityCooldowns.AbilityOneReadyAtTick },
            };
            InputCommand input = new InputCommand(tick, float2.zero, 0f, 0f, false)
            {
                PressedButtons = PlayerInputButtons.AbilityOne
            };
            MovementBody body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = MOVE_SPEED,
                JumpSpeed = JUMP_SPEED
            };

            return _testComposition.Get<PlayerSimulationStep>().Execute(state, input, body, world, world.MovementSettings, combatContent);
        }
    }
}
