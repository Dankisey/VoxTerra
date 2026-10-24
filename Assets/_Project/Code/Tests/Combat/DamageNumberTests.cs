using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Stats.Systems;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.Net.Replication;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class DamageNumberTests
    {
        private const uint ATTACKER_ID = 1u;
        private const uint TARGET_ID = 2u;
        private const byte ATTACKER_TEAM = 1;
        private const byte TARGET_TEAM = 2;
        private const ushort DAMAGE_DEALT_STAT_ID = 5;
        private const ushort DAMAGE_TAKEN_STAT_ID = 6;
        private const ushort INSPIRATION_STATUS_ID = 2;
        private const ushort MARK_STATUS_ID = 3;
        private const int LASTING_ONLY_PERIOD_TICKS = 1;
        private const float FULL_HEALTH = 100f;
        private const float FIRST_KATANA_STRIKE = 20f;
        private const float WHOLE_BODY_ZONE = 1f;
        private const float BATTLE_CRY_MULTIPLIER = 1.2f;
        private const float MARK_MULTIPLIER = 1.3f;
        private const float TOLERANCE = 0.0001f;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;
        private IGroup<GameEntity> _appliedDamage;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly PredictedHitDamage _predictedHitDamage;
        private readonly CombatModeRules _combatModeRules = new CombatModeRules();
        private readonly LastingEffectStackScaler _lastingEffectStackScaler = new LastingEffectStackScaler();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public DamageNumberTests()
        {
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _predictedHitDamage = _testComposition.Get<PredictedHitDamage>();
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
            _systems.Add(new RebuildStatModifiersSystem(_contexts, _catalog, lastingEffectStackScaler: _lastingEffectStackScaler));
            _systems.Add(new ResolveCombatStatsSystem(_contexts));
            _systems.Add(new ValidateDamageRequestsSystem(_contexts, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()));
            _systems.Add(new FilterDamageByPvPSystem(_contexts, playerInteractionDependency: _testComposition.Get<PlayerInteraction>()));
            _systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog, combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>()));
            _systems.Add(new ApplyDamageSystem(_contexts, _catalog,
                    combatDamageDependency: _testComposition.Get<CombatDamage>(),
                    combatInvisibilityDependency: _testComposition.Get<CombatInvisibility>(),
                    combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>(),
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    combatModeRules: _combatModeRules
                ));
            _systems.Add(new CleanupStatusRequestsSystem(_contexts));
            _systems.Add(new CleanupDamageRequestsSystem(_contexts));
            _systems.Initialize();
            _appliedDamage = _contexts.game.GetGroup(GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageApplied));
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void PredictedKatanaDamage_UnderBattleCryAndMark_MatchesServerDamage()
        {
            GameEntity attacker = CreateCombatant(ATTACKER_ID, FULL_HEALTH, ATTACKER_TEAM);
            GameEntity target = CreateCombatant(TARGET_ID, FULL_HEALTH, TARGET_TEAM);
            RequestStatus(ATTACKER_ID, INSPIRATION_STATUS_ID);
            RequestStatus(TARGET_ID, MARK_STATUS_ID);
            ExecuteAndClean(1u);

            float predicted = _predictedHitDamage.Of(FIRST_KATANA_STRIKE, WHOLE_BODY_ZONE, attacker, target);
            CreateDamageRequest(FIRST_KATANA_STRIKE * WHOLE_BODY_ZONE, 2u);
            float confirmed = ExecuteAndReadFullDamage(2u);

            float expected = FIRST_KATANA_STRIKE * BATTLE_CRY_MULTIPLIER * MARK_MULTIPLIER;
            Assert.That(confirmed, Is.EqualTo(expected).Within(TOLERANCE));
            Assert.That(predicted, Is.EqualTo(confirmed), "Predicted number must match the server number");
        }

        [Test]
        public void PredictedKatanaDamage_OnClientMirrors_UsesStatsSentByServer()
        {
            GameEntity serverAttacker = CreateCombatant(ATTACKER_ID, FULL_HEALTH, ATTACKER_TEAM);
            GameEntity serverTarget = CreateCombatant(TARGET_ID, FULL_HEALTH, TARGET_TEAM);
            RequestStatus(ATTACKER_ID, INSPIRATION_STATUS_ID);
            RequestStatus(TARGET_ID, MARK_STATUS_ID);
            ExecuteAndClean(1u);

            GameContext client = new Contexts().game;
            GameEntity attacker = MirrorOf(serverAttacker, client);
            GameEntity target = MirrorOf(serverTarget, client);

            float predicted = _predictedHitDamage.Of(FIRST_KATANA_STRIKE, WHOLE_BODY_ZONE, attacker, target);

            float expected = FIRST_KATANA_STRIKE * BATTLE_CRY_MULTIPLIER * MARK_MULTIPLIER;
            Assert.That(predicted, Is.EqualTo(expected).Within(TOLERANCE));
        }

        [Test]
        public void PredictedKatanaDamage_WithoutEntities_IsTheBaseStrike()
        {
            float predicted = _predictedHitDamage.Of(FIRST_KATANA_STRIKE, WHOLE_BODY_ZONE, null, null);

            Assert.That(predicted, Is.EqualTo(FIRST_KATANA_STRIKE));
        }

        [Test]
        public void ServerDamage_OnKillingBlow_KeepsFullStrikeButRemovesOnlyRemainingHealth()
        {
            const float REMAINING_HEALTH = 5f;
            const float STRIKE = 31f;

            CreateCombatant(ATTACKER_ID, FULL_HEALTH, ATTACKER_TEAM);
            GameEntity target = CreateCombatant(TARGET_ID, REMAINING_HEALTH, TARGET_TEAM);

            CreateDamageRequest(STRIKE, 1u);
            ExecuteWithoutCleanup(1u);
            GameEntity request = SingleAppliedDamage();

            Assert.That(request.damageApplied.Amount, Is.EqualTo(REMAINING_HEALTH), "Health lost equals the remaining health");
            Assert.That(request.damageApplied.FullAmount, Is.EqualTo(STRIKE), "Number shows the full hit damage");
            Assert.That(target.health.Current, Is.EqualTo(0f));

            _systems.Cleanup();
        }

        private GameEntity CreateCombatant(uint networkId, float health, byte teamId)
        {
            CombatStatBuffer stats = new CombatStatBuffer(_catalog.Definitions.Stats);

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
            entity.AddHealth(health, FULL_HEALTH);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddRespawnAtTick(0u);
            entity.AddTeamId(teamId);
            entity.AddPvPEnabled(true);
            entity.AddCombatModeUntilTick(0u);
            entity.AddCombatActionState(_combatActionStateMachine.Idle);
            entity.AddCombatInputBuffer(0u, PlayerInputButtons.None, 0f);
            entity.AddStamina(new DodgeDefinition().StaminaMax);
            entity.AddStaminaRegenBlockedUntilTick(0u);
            entity.AddCombatStats(stats);
            entity.AddCombatStatuses(default(CombatStatusBuffer));
            entity.AddCombatStatModifiers(default(CombatStatModifierBuffer));

            return entity;
        }

        private GameEntity MirrorOf(GameEntity server, GameContext client)
        {
            ReplicatedComponentCatalog replicated = _testComposition.Get<ReplicatedComponentCatalog>();
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(replicated);
            ReplicationWriter packet = new ReplicationWriter();
            GameEntity mirror = client.CreateEntity();
            mirror.isClientMirror = true;

            tracker.Track(server);
            tracker.WriteEverything(packet);
            tracker.Stop();
            _testComposition.Get<ReplicatedChangeApplier>().Apply(packet.WrittenBytes, mirror, replicated, _testComposition.Get<ReplicatedChangeApplier>().NothingSkipped);

            return mirror;
        }

        private void RequestStatus(uint targetNetworkId, ushort statusId)
        {
            _contexts.game.CreateEntity().AddStatusApplyRequest(targetNetworkId, ATTACKER_ID, statusId, 1f, 0u);
        }

        private CombatCatalogData CreateDefinitions()
        {
            StatDefinition damageDealt = _testComposition.Get<StatDefinition.StatDefinitionCreator>().Create(DAMAGE_DEALT_STAT_ID, CombatStatKind.DamageDealt, 1f);
            StatDefinition damageTaken = _testComposition.Get<StatDefinition.StatDefinitionCreator>().Create(DAMAGE_TAKEN_STAT_ID, CombatStatKind.DamageTaken, 1f);
            StatusDefinition inspiration = _testComposition.Get<StatusDefinition.StatusDefinitionCreator>().Create(INSPIRATION_STATUS_ID, 0, LASTING_ONLY_PERIOD_TICKS)
                .WithStackScope(StatusStackScope.PerSource)
                .WithLastingEffects(new ModifyStatLastingEffectData(damageDealt, 0f, BATTLE_CRY_MULTIPLIER));
            StatusDefinition mark = _testComposition.Get<StatusDefinition.StatusDefinitionCreator>().Create(MARK_STATUS_ID, 0, LASTING_ONLY_PERIOD_TICKS)
                .WithStackScope(StatusStackScope.PerSource)
                .WithLastingEffects(new ModifyStatLastingEffectData(damageTaken, 0f, MARK_MULTIPLIER));

            return new CombatCatalogData(
                new AbilityDefinition[0],
                new[] { inspiration, mark },
                new[] { damageDealt, damageTaken },
                new DamageTypeDefinition[0],
                new WeaponDefinition[0],
                new ProjectileDefinition[0]
            );
        }

        private void CreateDamageRequest(float amount, uint tick)
        {
            GameEntity request = _contexts.game.CreateEntity();

            request.AddDamageRequest(
                TARGET_ID,
                ATTACKER_ID,
                amount,
                CombatSourceKind.Action,
                (ushort)CombatActionId.Katana,
                0,
                1,
                tick,
                0u,
                false
            );
        }

        private float ExecuteAndReadFullDamage(uint tick)
        {
            ExecuteWithoutCleanup(tick);
            float fullAmount = SingleAppliedDamage().damageApplied.FullAmount;
            _systems.Cleanup();

            return fullAmount;
        }

        private GameEntity SingleAppliedDamage()
        {
            GameEntity[] applied = _appliedDamage.GetEntities();

            Assert.That(applied.Length, Is.EqualTo(1), "Hit must use exactly one request");

            return applied[0];
        }

        private void ExecuteAndClean(uint tick)
        {
            ExecuteWithoutCleanup(tick);
            _systems.Cleanup();
        }

        private void ExecuteWithoutCleanup(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);

            _systems.Execute();
        }
    }
}
