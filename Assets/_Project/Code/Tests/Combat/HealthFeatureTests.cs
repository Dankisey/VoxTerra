using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Net;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Авторитетные правила здоровья до появления оружия и боевых hit-query.</summary>
    [TestFixture]
    public sealed class HealthFeatureTests
    {
        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _systems = new Systems();
            _systems.Add(new ValidateDamageRequestsSystem(_contexts));
            _systems.Add(new FilterDamageByPvPSystem(_contexts));
            _systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog));
            _systems.Add(new ApplyDamageSystem(_contexts));
            _systems.Add(new MarkDeadSystem(_contexts, _catalog));
            _systems.Add(new RegenerateHealthSystem(_contexts, _catalog));
            _systems.Add(new RespawnDeadSystem(_contexts, _catalog));
            _systems.Add(new CleanupDamageRequestsSystem(_contexts));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
        }

        [TestCase(true, true, 1, 2, 80f)]
        [TestCase(true, true, 1, 1, 100f)]
        [TestCase(true, false, 1, 2, 100f)]
        [TestCase(false, true, 1, 2, 100f)]
        public void Execute_PlayerDamageRequiresMutualPvPAndDifferentTeams(
            bool sourcePvP,
            bool targetPvP,
            byte sourceTeam,
            byte targetTeam,
            float expectedHealth)
        {
            GameEntity source = CreateCombatant(1u, 100f, sourceTeam, sourcePvP);
            GameEntity target = CreateCombatant(2u, 100f, targetTeam, targetPvP);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(expectedHealth));
        }

        [Test]
        public void Execute_SpawnProtectionAndDodgeIFramesBlockDamage()
        {
            GameEntity source = CreateCombatant(1u, 100f, 1, true);
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            target.ReplaceSpawnProtectionUntilTick(5u);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f));

            target.ReplaceSpawnProtectionUntilTick(0u);
            target.ReplaceCombatActionState(
                (ushort)CombatActionId.Dodge,
                (byte)CombatActionPhase.Dodge,
                5u,
                17u,
                5u,
                1u,
                0,
                0f,
                0u,
                0);
            target.ReplaceDodgeIFramesUntilTick(13u);
            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 6u);
            ExecuteAndClean(6u);

            Assert.That(target.health.Current, Is.EqualTo(100f));

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 13u);
            ExecuteAndClean(13u);

            Assert.That(target.health.Current, Is.EqualTo(80f));
        }

        [Test]
        public void Execute_OverkillMarksDeathOnlyOnceAndCancelsAction()
        {
            GameEntity source = CreateCombatant(1u, 100f, 1, true);
            GameEntity target = CreateCombatant(2u, 10f, 2, true);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 100f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(0f));
            Assert.That(target.isDead, Is.True);
            Assert.That(target.deathTick.Value, Is.EqualTo(1u));
            Assert.That(target.combatActionState.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Dead));

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 5f, 2u);
            ExecuteAndClean(2u);

            Assert.That(target.deathTick.Value, Is.EqualTo(1u));
        }

        [Test]
        public void Execute_RegenerationWaitsForDamageDelayAndFreeMode()
        {
            GameEntity target = CreateCombatant(1u, 50f, 1, false);
            target.ReplaceLastDamagedTick(0u);

            ExecuteAndClean((uint)HealthDefinition.DEFAULT_REGEN_DELAY_TICKS - 1u);

            Assert.That(target.health.Current, Is.EqualTo(50f));

            ExecuteAndClean((uint)HealthDefinition.DEFAULT_REGEN_DELAY_TICKS);

            Assert.That(target.health.Current, Is.EqualTo(
                50f + HealthDefinition.DEFAULT_REGEN_PER_TICK).Within(0.00001f));

            target.ReplaceCombatModeUntilTick(200u);
            ExecuteAndClean(100u);

            Assert.That(target.health.Current, Is.EqualTo(
                50f + HealthDefinition.DEFAULT_REGEN_PER_TICK).Within(0.00001f));
        }

        [Test]
        public void Execute_RespawnRestoresCoreStateAndStartsProtection()
        {
            GameEntity target = CreateCombatant(1u, 0f, 1, false);
            target.isDead = true;
            target.ReplaceRespawnAtTick(10u);
            target.ReplacePosition(new float3(9f, 9f, 9f));
            target.ReplaceSpawnPosition(new float3(2f, 3f, 4f));
            target.ReplaceStamina(1f);
            target.ReplaceCombatActionState(
                (ushort)CombatActionId.Dodge,
                (byte)CombatActionPhase.Dodge,
                1u,
                13u,
                1u,
                1u,
                0,
                0f,
                0u,
                0);

            ExecuteAndClean(9u);

            Assert.That(target.isDead, Is.True);

            ExecuteAndClean(10u);

            Assert.That(target.isDead, Is.False);
            Assert.That(target.health.Current, Is.EqualTo(target.health.Max));
            Assert.That(target.position.Value, Is.EqualTo(new float3(2f, 3f, 4f)));
            Assert.That(target.stamina.Value, Is.EqualTo(DodgeDefinition.Default.StaminaMax));
            Assert.That(target.spawnProtectionUntilTick.Value, Is.EqualTo(
                10u + (uint)HealthDefinition.DEFAULT_SPAWN_PROTECTION_TICKS));
            Assert.That(target.combatActionState.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Neutral));
        }

        private GameEntity CreateCombatant(uint networkId, float health, byte teamId, bool isPvPEnabled)
        {
            GameEntity entity = _contexts.game.CreateEntity();
            float3 position = new float3(networkId, 1f, 0f);

            entity.AddNetworkId(networkId);
            entity.isPlayer = true;
            entity.AddPosition(position);
            entity.AddSpawnPosition(position);
            entity.AddRotation(quaternion.identity);
            entity.AddBodyYaw(0f);
            entity.AddVelocity(float3.zero);
            entity.AddDirection(float3.zero);
            entity.AddHealth(health, 100f);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddRespawnAtTick(0u);
            entity.AddSpawnProtectionUntilTick(0u);
            entity.AddTeamId(teamId);
            entity.AddPvPEnabled(isPvPEnabled);
            entity.AddCombatModeUntilTick(0u);
            entity.AddCombatActionState((ushort)CombatActionId.None, (byte)CombatActionPhase.Neutral, 0u, 0u, 0u, 0u, 0, 0f, 0u, 0);
            entity.AddCombatInputBuffer(0u, PlayerInputButtons.None, 0f);
            entity.AddStamina(DodgeDefinition.Default.StaminaMax);
            entity.AddStaminaRegenBlockedUntilTick(0u);
            entity.AddDodgeIFramesUntilTick(0u);

            return entity;
        }

        private void CreateDamageRequest(uint targetNetworkId, uint sourceNetworkId, float amount, uint tick)
        {
            GameEntity request = _contexts.game.CreateEntity();

            request.AddDamageRequest(
                targetNetworkId,
                sourceNetworkId,
                amount,
                CombatSourceKind.Action,
                1,
                1,
                1,
                tick,
                0u);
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
