using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Gameplay.Features.Stats.Systems;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatStatsTests
    {
        private const ushort MOVE_SPEED_STAT_ID = 4;
        private const float BASE_MOVE_SPEED = 6f;
        private const int MODIFIER_DURATION_TICKS = 30;
        private const int PERIOD_TICKS = 1;
        private const int THREE_STACKS = 3;
        private const float STACKED_MULTIPLIER = 1.25f;

        private const ushort ADD_TWO_STATUS_ID = 1;
        private const ushort TIMES_ONE_AND_HALF_STATUS_ID = 2;
        private const ushort ADD_THREE_TIMES_QUARTER_STATUS_ID = 3;
        private const ushort ADD_ONE_TIMES_HALF_STATUS_ID = 4;
        private const ushort ADD_FOUR_FOR_A_WHILE_STATUS_ID = 5;
        private const ushort STACKING_STATUS_ID = 6;
        private const ushort STACKING_WITHOUT_GROWTH_STATUS_ID = 7;
        private const ushort KEPT_ON_DEATH_STATUS_ID = 8;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;
        private readonly LastingEffectStackScaler _lastingEffectStackScaler;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatStatsTests()
        {
            _lastingEffectStackScaler = _testComposition.Get<LastingEffectStackScaler>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CreateDefinitions());
            _systems = new Systems();
            _systems.Add(new ApplyStatusRequestsSystem(_contexts, _catalog,
                    statusApplierDependency: _testComposition.Get<StatusApplier>(),
                    statusCarrierFinderDependency: _testComposition.Get<StatusCarrierFinder>()
                ));
            _systems.Add(new ExpireStatusesSystem(_contexts, combatStatusWriterDependency: _testComposition.Get<CombatStatusWriter>()));
            _systems.Add(new RemoveStatusesOnDeathSystem(_contexts, _catalog, combatStatusWriterDependency: _testComposition.Get<CombatStatusWriter>()));
            _systems.Add(new CleanupStatusRequestsSystem(_contexts));
            _systems.Add(new RebuildStatModifiersSystem(_contexts, _catalog, lastingEffectStackScaler: _lastingEffectStackScaler));
            _systems.Add(new ResolveCombatStatsSystem(_contexts));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void Resolve_AppliesAdditiveBeforeMultiplicative()
        {
            GameEntity entity = CreateCombatant(1u);

            RequestStatus(entity.networkId.Value, 2u, ADD_TWO_STATUS_ID);
            RequestStatus(entity.networkId.Value, 2u, TIMES_ONE_AND_HALF_STATUS_ID);
            ExecuteAndClean(1u);

            Assert.That(entity.moveSpeed.Value, Is.EqualTo((BASE_MOVE_SPEED + 2f) * 1.5f).Within(0.0001f));
        }

        [Test]
        public void Resolve_DoesNotDependOnOrderOfArrival()
        {
            GameEntity first = CreateCombatant(1u);
            GameEntity second = CreateCombatant(2u);

            RequestStatus(first.networkId.Value, 5u, ADD_THREE_TIMES_QUARTER_STATUS_ID);
            RequestStatus(first.networkId.Value, 4u, ADD_ONE_TIMES_HALF_STATUS_ID);
            RequestStatus(second.networkId.Value, 4u, ADD_ONE_TIMES_HALF_STATUS_ID);
            RequestStatus(second.networkId.Value, 5u, ADD_THREE_TIMES_QUARTER_STATUS_ID);
            ExecuteAndClean(1u);

            Assert.That(first.moveSpeed.Value, Is.EqualTo(second.moveSpeed.Value));
        }

        [Test]
        public void Resolve_RunsOnlyWhenStatusSetChanges()
        {
            GameEntity entity = CreateCombatant(1u);

            RequestStatus(entity.networkId.Value, 2u, ADD_TWO_STATUS_ID);
            ExecuteAndClean(1u);

            entity.ReplaceMoveSpeed(0f);
            ExecuteAndClean(2u);

            Assert.That(entity.moveSpeed.Value, Is.EqualTo(0f));
            Assert.That(entity.isCombatStatsDirty, Is.False);
        }

        [Test]
        public void Expire_OfTheStatus_ReturnsBaseValue()
        {
            GameEntity entity = CreateCombatant(1u);

            RequestStatus(entity.networkId.Value, 2u, ADD_FOUR_FOR_A_WHILE_STATUS_ID);
            ExecuteAndClean(1u);

            Assert.That(entity.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED + 4f).Within(0.0001f));

            ExecuteAndClean(1u + MODIFIER_DURATION_TICKS);

            Assert.That(entity.combatStatModifiers.Value.Count, Is.EqualTo(0));
            Assert.That(entity.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED).Within(0.0001f));
        }

        [Test]
        public void Apply_OfTheSameStatus_RefreshesInsteadOfTakingAnotherSlot()
        {
            GameEntity entity = CreateCombatant(1u);

            RequestStatus(entity.networkId.Value, 2u, ADD_FOUR_FOR_A_WHILE_STATUS_ID);
            ExecuteAndClean(1u);
            RequestStatus(entity.networkId.Value, 2u, ADD_FOUR_FOR_A_WHILE_STATUS_ID);
            ExecuteAndClean(2u);

            Assert.That(entity.combatStatModifiers.Value.Count, Is.EqualTo(1));
            Assert.That(entity.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED + 4f).Within(0.0001f));
        }

        [Test]
        public void Death_RemovesModifiersOfStatusesMarkedForIt()
        {
            GameEntity entity = CreateCombatant(1u);

            RequestStatus(entity.networkId.Value, 2u, ADD_TWO_STATUS_ID);
            RequestStatus(entity.networkId.Value, 2u, KEPT_ON_DEATH_STATUS_ID);
            ExecuteAndClean(1u);
            entity.isDead = true;
            ExecuteAndClean(2u);

            Assert.That(entity.combatStatModifiers.Value.Count, Is.EqualTo(1));
            Assert.That(entity.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED * 1.5f).Within(0.0001f));
        }

        [Test]
        public void Apply_ToDeadTarget_IsIgnored()
        {
            GameEntity entity = CreateCombatant(1u);
            entity.isDead = true;

            RequestStatus(entity.networkId.Value, 2u, KEPT_ON_DEATH_STATUS_ID);
            ExecuteAndClean(1u);

            Assert.That(entity.combatStatModifiers.Value.Count, Is.EqualTo(0));
            Assert.That(entity.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED).Within(0.0001f));
        }

        [Test]
        public void MultiplyStackPolicy_OnThreeStacks_RaisesTheMultiplierToTheThirdPower()
        {
            GameEntity entity = CreateCombatant(1u);

            for (uint tick = 1u; tick <= THREE_STACKS; tick++)
            {
                RequestStatus(entity.networkId.Value, 2u, STACKING_STATUS_ID);
                ExecuteAndClean(tick);
            }

            float cube = STACKED_MULTIPLIER * STACKED_MULTIPLIER * STACKED_MULTIPLIER;

            Assert.That(entity.combatStatuses.Value.EntryAt(0).Stacks, Is.EqualTo(THREE_STACKS));
            Assert.That(entity.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED * cube).Within(0.0001f));
        }

        [Test]
        public void NoneStackPolicy_OnThreeStacks_KeepsTheMultiplierOfOneStack()
        {
            GameEntity entity = CreateCombatant(1u);

            for (uint tick = 1u; tick <= THREE_STACKS; tick++)
            {
                RequestStatus(entity.networkId.Value, 2u, STACKING_WITHOUT_GROWTH_STATUS_ID);
                ExecuteAndClean(tick);
            }

            Assert.That(entity.combatStatuses.Value.EntryAt(0).Stacks, Is.EqualTo(THREE_STACKS));
            Assert.That(entity.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED * STACKED_MULTIPLIER).Within(0.0001f));
        }

        [Test]
        public void StackScaler_WithMultiplyPolicy_MultipliesTheAdditionByStacks()
        {
            ModifyStatLastingEffectData modifier = new ModifyStatLastingEffectData(
                null,
                2f,
                STACKED_MULTIPLIER,
                LastingEffectStackPolicy.Multiply
            );

            Assert.That(_lastingEffectStackScaler.AddOf(modifier, THREE_STACKS), Is.EqualTo(6f));
            Assert.That(
                _lastingEffectStackScaler.MultiplierOf(modifier, THREE_STACKS),
                Is.EqualTo(STACKED_MULTIPLIER * STACKED_MULTIPLIER * STACKED_MULTIPLIER).Within(0.00001f)
            );
        }

        private CombatCatalogData CreateDefinitions()
        {
            StatDefinition moveSpeed = _testComposition.Get<StatDefinition.StatDefinitionCreator>().Create(MOVE_SPEED_STAT_ID, CombatStatKind.MoveSpeed, BASE_MOVE_SPEED);

            StatusDefinition[] statuses =
            {
                Modifying(ADD_TWO_STATUS_ID, 0, new ModifyStatLastingEffectData(moveSpeed, 2f, 1f)),
                Modifying(TIMES_ONE_AND_HALF_STATUS_ID, 0, new ModifyStatLastingEffectData(moveSpeed, 0f, 1.5f))
                    .WithRemoveOnDeath(true),
                Modifying(ADD_THREE_TIMES_QUARTER_STATUS_ID, 0, new ModifyStatLastingEffectData(moveSpeed, 3f, 1.25f)),
                Modifying(ADD_ONE_TIMES_HALF_STATUS_ID, 0, new ModifyStatLastingEffectData(moveSpeed, 1f, 0.5f)),
                Modifying(ADD_FOUR_FOR_A_WHILE_STATUS_ID, MODIFIER_DURATION_TICKS, new ModifyStatLastingEffectData(moveSpeed, 4f, 1f)),
                Modifying(STACKING_STATUS_ID, 0, new ModifyStatLastingEffectData(moveSpeed, 0f, STACKED_MULTIPLIER, LastingEffectStackPolicy.Multiply))
                    .WithStackPolicy(StatusStackPolicy.AddStack)
                    .WithMaxStacks(THREE_STACKS),
                Modifying(STACKING_WITHOUT_GROWTH_STATUS_ID, 0, new ModifyStatLastingEffectData(moveSpeed, 0f, STACKED_MULTIPLIER))
                    .WithStackPolicy(StatusStackPolicy.AddStack)
                    .WithMaxStacks(THREE_STACKS),
                Modifying(KEPT_ON_DEATH_STATUS_ID, 0, new ModifyStatLastingEffectData(moveSpeed, 0f, 1.5f))
                    .WithRemoveOnDeath(false)
            };

            return new CombatCatalogData(
                new AbilityDefinition[0],
                statuses,
                new[] { moveSpeed },
                new DamageTypeDefinition[0],
                new WeaponDefinition[0],
                new ProjectileDefinition[0]
            );
        }

        private StatusDefinition Modifying(ushort id, int durationTicks, ModifyStatLastingEffectData modifier)
        {
            return _testComposition.Get<StatusDefinition.StatusDefinitionCreator>().Create(id, durationTicks, PERIOD_TICKS)
                .WithStackScope(StatusStackScope.PerSource)
                .WithLastingEffects(modifier);
        }

        private void RequestStatus(uint targetNetworkId, uint sourceNetworkId, ushort statusId)
        {
            GameEntity request = _contexts.game.CreateEntity();
            request.AddStatusApplyRequest(targetNetworkId, sourceNetworkId, statusId, 1f, 0u);
        }

        private GameEntity CreateCombatant(uint networkId)
        {
            CombatStatBuffer stats = new CombatStatBuffer(_catalog.Definitions.Stats);

            GameEntity entity = _contexts.game.CreateEntity();
            entity.AddNetworkId(networkId);
            entity.AddPosition(float3.zero);
            entity.AddCombatStats(stats);
            entity.AddCombatStatuses(default(CombatStatusBuffer));
            entity.AddCombatStatModifiers(default(CombatStatModifierBuffer));
            entity.AddMoveSpeed(BASE_MOVE_SPEED);

            return entity;
        }

        private void ExecuteAndClean(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);

            _systems.Execute();
            _systems.Cleanup();
        }
    }
}
