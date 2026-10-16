using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class StatusRuntimeTests
    {
        private const ushort BURN_STATUS_ID = 1;
        private const ushort PHYSICAL_DAMAGE_TYPE_ID = 1;
        private const ushort BURN_ANIMATION_ID = 1;
        private const int BURN_DURATION_TICKS = 60;
        private const int BURN_PERIOD_TICKS = 10;
        private const int BURN_MAX_STACKS = 3;
        private const float BURN_DAMAGE = 2f;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CatalogWith(StatusStackPolicy.AddStack, StatusStackScope.PerSource, true));
            _systems = CreateSystems();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void Apply_WithGlobalScope_KeepsOneSlotForEverySource()
        {
            UseCatalog(StatusStackPolicy.RefreshDuration, StatusStackScope.Global, true);
            GameEntity target = CreateCombatant(1u);

            RequestStatus(target.networkId.Value, 2u, 1f);
            RequestStatus(target.networkId.Value, 3u, 1f);
            ExecuteAndClean(1u);

            Assert.That(target.combatStatuses.Value.Count, Is.EqualTo(1));
        }

        [Test]
        public void Apply_WithPerSourceScope_KeepsSlotPerSource()
        {
            GameEntity target = CreateCombatant(1u);

            RequestStatus(target.networkId.Value, 2u, 1f);
            RequestStatus(target.networkId.Value, 3u, 1f);
            ExecuteAndClean(1u);

            Assert.That(target.combatStatuses.Value.Count, Is.EqualTo(2));
        }

        [Test]
        public void Apply_WithAddStackPolicy_GrowsStacksUpToLimit()
        {
            GameEntity target = CreateCombatant(1u);

            for (uint tick = 1u; tick <= 5u; tick++)
            {
                RequestStatus(target.networkId.Value, 2u, 1f);
                ExecuteAndClean(tick);
            }

            Assert.That(target.combatStatuses.Value.EntryAt(0).Stacks, Is.EqualTo(BURN_MAX_STACKS));
        }

        [Test]
        public void Apply_WithReplaceStrongerPolicy_IgnoresWeakerAndTakesStronger()
        {
            UseCatalog(StatusStackPolicy.ReplaceStronger, StatusStackScope.Global, true);
            GameEntity target = CreateCombatant(1u);

            RequestStatus(target.networkId.Value, 2u, 3f);
            ExecuteAndClean(1u);
            RequestStatus(target.networkId.Value, 2u, 1f);
            ExecuteAndClean(2u);

            Assert.That(target.combatStatuses.Value.EntryAt(0).Potency, Is.EqualTo(3f));

            RequestStatus(target.networkId.Value, 2u, 5f);
            ExecuteAndClean(3u);

            Assert.That(target.combatStatuses.Value.EntryAt(0).Potency, Is.EqualTo(5f));
        }

        [Test]
        public void Apply_WithExtendDurationPolicy_AddsItsDurationToWhatIsLeft()
        {
            UseCatalog(StatusStackPolicy.ExtendDuration, StatusStackScope.Global, true);
            GameEntity target = CreateCombatant(1u);

            RequestStatus(target.networkId.Value, 2u, 1f);
            ExecuteAndClean(1u);
            RequestStatus(target.networkId.Value, 2u, 1f);
            ExecuteAndClean(11u);

            CombatStatusEntry status = target.combatStatuses.Value.EntryAt(0);

            Assert.That(status.ExpiresAtTick, Is.EqualTo(1u + BURN_DURATION_TICKS + BURN_DURATION_TICKS));
            Assert.That(status.AppliedAtTick, Is.EqualTo(1u), "продление не начинает статус заново");
            Assert.That(status.Stacks, Is.EqualTo(1));
        }

        [Test]
        public void Apply_WithRefreshDurationPolicy_StartsTheDurationOver()
        {
            UseCatalog(StatusStackPolicy.RefreshDuration, StatusStackScope.Global, true);
            GameEntity target = CreateCombatant(1u);

            RequestStatus(target.networkId.Value, 2u, 1f);
            ExecuteAndClean(1u);
            RequestStatus(target.networkId.Value, 2u, 1f);
            ExecuteAndClean(11u);

            Assert.That(target.combatStatuses.Value.EntryAt(0).ExpiresAtTick, Is.EqualTo(11u + BURN_DURATION_TICKS));
        }

        [Test]
        public void Execute_AfterDuration_RemovesStatus()
        {
            GameEntity target = CreateCombatant(1u);

            RequestStatus(target.networkId.Value, 2u, 1f);
            ExecuteAndClean(1u);
            ExecuteAndClean(1u + BURN_DURATION_TICKS);

            Assert.That(target.combatStatuses.Value.Count, Is.EqualTo(0));
        }

        [Test]
        public void Execute_WithDispelRequest_RemovesStatusEarly()
        {
            GameEntity target = CreateCombatant(1u);

            RequestStatus(target.networkId.Value, 2u, 1f);
            ExecuteAndClean(1u);

            GameEntity dispel = _contexts.game.CreateEntity();
            dispel.AddStatusDispelRequest(target.networkId.Value, BURN_STATUS_ID);
            ExecuteAndClean(2u);

            Assert.That(target.combatStatuses.Value.Count, Is.EqualTo(0));
        }

        [Test]
        public void Execute_OnDeath_RemovesOnlyStatusesMarkedForIt()
        {
            GameEntity target = CreateCombatant(1u);

            RequestStatus(target.networkId.Value, 2u, 1f);
            ExecuteAndClean(1u);
            target.isDead = true;
            ExecuteAndClean(2u);

            Assert.That(target.combatStatuses.Value.Count, Is.EqualTo(0));

            UseCatalog(StatusStackPolicy.AddStack, StatusStackScope.PerSource, false);
            GameEntity survivor = CreateCombatant(2u);
            RequestStatus(survivor.networkId.Value, 3u, 1f);
            ExecuteAndClean(3u);
            survivor.isDead = true;
            ExecuteAndClean(4u);

            Assert.That(survivor.combatStatuses.Value.Count, Is.EqualTo(1));
        }

        [Test]
        public void Execute_OnPeriodTick_DealsDamageScaledByStacks()
        {
            GameEntity target = CreateCombatant(1u);

            RequestStatus(target.networkId.Value, 2u, 1f);
            RequestStatus(target.networkId.Value, 2u, 1f);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f));

            ExecuteAndClean(1u + BURN_PERIOD_TICKS);

            Assert.That(target.health.Current, Is.EqualTo(100f - BURN_DAMAGE * 2f).Within(0.0001f));
        }

        [Test]
        public void Apply_WhenBufferIsFull_RejectsExtraStatusWithError()
        {
            GameEntity target = CreateCombatant(1u);

            for (uint source = 2u; source < 2u + CombatRuntimeLimits.STATUS_CAPACITY; source++)
                RequestStatus(target.networkId.Value, source, 1f);

            ExecuteAndClean(1u);

            Assert.That(target.combatStatuses.Value.Count, Is.EqualTo(CombatRuntimeLimits.STATUS_CAPACITY));

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Набор статусов переполнен"));
            RequestStatus(target.networkId.Value, 100u, 1f);
            ExecuteAndClean(2u);

            Assert.That(target.combatStatuses.Value.Count, Is.EqualTo(CombatRuntimeLimits.STATUS_CAPACITY));
        }

        private void UseCatalog(StatusStackPolicy policy, StatusStackScope scope, bool removeOnDeath)
        {
            _catalog.ApplyDefinitionsForAuthoring(CatalogWith(policy, scope, removeOnDeath));
            _systems.TearDown();
            _systems = CreateSystems();
        }

        private Systems CreateSystems()
        {
            Systems systems = new Systems();
            systems.Add(new ApplyStatusRequestsSystem(_contexts, _catalog));
            systems.Add(new EmitPeriodicStatusEffectsSystem(_contexts, _catalog));
            systems.Add(new ExpireStatusesSystem(_contexts));
            systems.Add(new DispelStatusesSystem(_contexts));
            systems.Add(new RemoveStatusesOnDeathSystem(_contexts, _catalog));
            systems.Add(new CleanupStatusRequestsSystem(_contexts));
            systems.Add(new ValidateDamageRequestsSystem(_contexts));
            systems.Add(new FilterDamageByPvPSystem(_contexts));
            systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog));
            systems.Add(new ApplyDamageSystem(_contexts, _catalog));
            systems.Add(new CleanupDamageRequestsSystem(_contexts));
            systems.Initialize();

            return systems;
        }

        private static CombatCatalogData CatalogWith(StatusStackPolicy policy, StatusStackScope scope, bool removeOnDeath)
        {
            DamageTypeDefinition physical = DamageTypeDefinition.Create(PHYSICAL_DAMAGE_TYPE_ID);

            StatusDefinition burn = StatusDefinition.Create(
                BURN_STATUS_ID,
                BURN_DURATION_TICKS,
                BURN_PERIOD_TICKS,
                new DamageCombatEffectData(BURN_DAMAGE, physical)
            )
                .WithMaxStacks(BURN_MAX_STACKS)
                .WithStackPolicy(policy)
                .WithStackScope(scope)
                .WithRemoveOnDeath(removeOnDeath)
                .WithMaximumSourceInstances(CombatRuntimeLimits.STATUS_CAPACITY);

            return new CombatCatalogData(
                new AbilityDefinition[0],
                new[] { burn },
                new StatDefinition[0],
                new[] { physical },
                new WeaponDefinition[0],
                new ProjectileDefinition[0]
            );
        }

        private void RequestStatus(uint targetNetworkId, uint sourceNetworkId, float potency)
        {
            GameEntity request = _contexts.game.CreateEntity();
            request.AddStatusApplyRequest(targetNetworkId, sourceNetworkId, BURN_STATUS_ID, potency, 0u);
        }

        private GameEntity CreateCombatant(uint networkId)
        {
            GameEntity entity = _contexts.game.CreateEntity();

            entity.AddNetworkId(networkId);
            entity.AddPosition(float3.zero);
            entity.AddHealth(100f, 100f);
            entity.AddLastDamagedTick(0u);
            entity.AddTeamId(0);
            entity.AddPvPEnabled(false);
            entity.AddCombatStatuses(default(CombatStatusBuffer));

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
