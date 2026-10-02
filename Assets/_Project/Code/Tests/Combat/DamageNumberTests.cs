using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Stats.Systems;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.Net.Replication;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Цифра над целью обязана показывать то же число, что посчитал сервер.</summary>
    /// <remarks>
    /// Множители урона — статы обеих сторон: клич усиливает бьющего, метка ослабляет цель.
    /// Цифра — полная сила удара, без обрезки по остатку здоровья: так решил пользователь 2026-09-27.
    /// </remarks>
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

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CreateDefinitions());
            _systems = new Systems();
            _systems.Add(new ApplyStatusRequestsSystem(_contexts, _catalog));
            _systems.Add(new RebuildStatModifiersSystem(_contexts, _catalog));
            _systems.Add(new ResolveCombatStatsSystem(_contexts));
            _systems.Add(new ValidateDamageRequestsSystem(_contexts));
            _systems.Add(new FilterDamageByPvPSystem(_contexts));
            _systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog));
            _systems.Add(new ApplyDamageSystem(_contexts, _catalog));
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

        /// <remarks>
        /// Так цифра разошлась с уроном в игре: предсказание брало одну базу удара, а сервер
        /// умножал её на клич бьющего и метку цели. 20 на экране против 31.2 в здоровье.
        /// </remarks>
        [Test]
        public void PredictedKatanaDamage_UnderBattleCryAndMark_MatchesServerDamage()
        {
            GameEntity attacker = CreateCombatant(ATTACKER_ID, FULL_HEALTH, ATTACKER_TEAM);
            GameEntity target = CreateCombatant(TARGET_ID, FULL_HEALTH, TARGET_TEAM);
            RequestStatus(ATTACKER_ID, INSPIRATION_STATUS_ID);
            RequestStatus(TARGET_ID, MARK_STATUS_ID);
            ExecuteAndClean(1u);

            float predicted = PredictedHitDamage.Of(FIRST_KATANA_STRIKE, WHOLE_BODY_ZONE, attacker, target);
            CreateDamageRequest(FIRST_KATANA_STRIKE * WHOLE_BODY_ZONE, 2u);
            float confirmed = ExecuteAndReadFullDamage(2u);

            float expected = FIRST_KATANA_STRIKE * BATTLE_CRY_MULTIPLIER * MARK_MULTIPLIER;
            Assert.That(confirmed, Is.EqualTo(expected).Within(TOLERANCE));
            Assert.That(predicted, Is.EqualTo(confirmed), "предсказанная цифра обязана совпасть с серверной");
        }

        /// <remarks>
        /// У чистого клиента статы обеих сторон лежат в зеркалах — их кладёт туда репликатор.
        /// Предсказание обязано брать их оттуда и получать то же число, что сервер.
        /// </remarks>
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

            float predicted = PredictedHitDamage.Of(FIRST_KATANA_STRIKE, WHOLE_BODY_ZONE, attacker, target);

            float expected = FIRST_KATANA_STRIKE * BATTLE_CRY_MULTIPLIER * MARK_MULTIPLIER;
            Assert.That(predicted, Is.EqualTo(expected).Within(TOLERANCE));
        }

        /// <summary>Без сущностей, как до приезда номера, множителей нет, и цифра равна базе удара.</summary>
        [Test]
        public void PredictedKatanaDamage_WithoutEntities_IsTheBaseStrike()
        {
            float predicted = PredictedHitDamage.Of(FIRST_KATANA_STRIKE, WHOLE_BODY_ZONE, null, null);

            Assert.That(predicted, Is.EqualTo(FIRST_KATANA_STRIKE));
        }

        /// <remarks>
        /// Здоровье списывается обрезанным, а в сообщение уходит полная сила удара: иначе у жертвы
        /// и у атакующего на добивании были бы разные цифры.
        /// </remarks>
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

            Assert.That(request.damageApplied.Amount, Is.EqualTo(REMAINING_HEALTH), "здоровья списано ровно столько, сколько было");
            Assert.That(request.damageApplied.FullAmount, Is.EqualTo(STRIKE), "цифра — полная сила удара");
            Assert.That(target.health.Current, Is.EqualTo(0f));

            _systems.Cleanup();
        }

        private GameEntity CreateCombatant(uint networkId, float health, byte teamId)
        {
            CombatStatBuffer stats = CombatStatBuffer.FromDefinitions(_catalog.Definitions.Stats);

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
            entity.AddCombatActionState(CombatActionStateMachine.Idle);
            entity.AddCombatInputBuffer(0u, PlayerInputButtons.None, 0f);
            entity.AddStamina(DodgeDefinition.Default.StaminaMax);
            entity.AddStaminaRegenBlockedUntilTick(0u);
            entity.AddCombatStats(stats);
            entity.AddCombatStatuses(default(CombatStatusBuffer));
            entity.AddCombatStatModifiers(default(CombatStatModifierBuffer));

            return entity;
        }

        /// <summary>Зеркало чистого клиента, получившее всё, что знает о сущности сервер.</summary>
        private static GameEntity MirrorOf(GameEntity server, GameContext client)
        {
            ReplicatedComponentCatalog replicated = ReplicatedComponentCatalog.Game;
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(replicated);
            ReplicationWriter packet = new ReplicationWriter();
            GameEntity mirror = client.CreateEntity();
            mirror.isClientMirror = true;

            tracker.Track(server);
            tracker.WriteEverything(packet);
            tracker.Stop();
            ReplicatedChangeApplier.Apply(packet.Written, mirror, replicated, ReplicatedChangeApplier.NothingSkipped);

            return mirror;
        }

        /// <remarks>Оба статуса ставит атакующий: клич на себя, метку на цель.</remarks>
        private void RequestStatus(uint targetNetworkId, ushort statusId)
        {
            _contexts.game.CreateEntity().AddStatusApplyRequest(targetNetworkId, ATTACKER_ID, statusId, 1f, 0u);
        }

        private static CombatCatalogData CreateDefinitions()
        {
            StatDefinition damageDealt = StatDefinition.Create(DAMAGE_DEALT_STAT_ID, CombatStatKind.DamageDealt, 1f);
            StatDefinition damageTaken = StatDefinition.Create(DAMAGE_TAKEN_STAT_ID, CombatStatKind.DamageTaken, 1f);
            StatusDefinition inspiration = StatusDefinition.Create(INSPIRATION_STATUS_ID, 0, LASTING_ONLY_PERIOD_TICKS)
                .WithStackScope(StatusStackScope.PerSource)
                .WithLastingEffects(new ModifyStatLastingEffectData(damageDealt, 0f, BATTLE_CRY_MULTIPLIER));
            StatusDefinition mark = StatusDefinition.Create(MARK_STATUS_ID, 0, LASTING_ONLY_PERIOD_TICKS)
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

            Assert.That(applied.Length, Is.EqualTo(1), "удар обязан пройти ровно одним запросом");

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
