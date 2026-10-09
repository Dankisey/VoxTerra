using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Несколько запросов здоровья в одном тике: кто добивает, кому достаётся вампиризм, кого лечат.</summary>
    /// <remarks>
    /// Настоящая HealthFeature в боевом порядке. Списанный урон режется остатком здоровья, поэтому при
    /// нескольких ударах по одной цели важен их порядок: он идёт по номеру пачки эффектов, то есть по
    /// порядку выпуска, и не зависит от того, какая сущность запроса создана раньше.
    /// </remarks>
    [TestFixture]
    public sealed class HealthResolutionTests
    {
        private const uint TICK = 100u;
        private const ushort LIFESTEAL_STATUS_ID = 1;
        private const int LIFESTEAL_TICKS = 300;
        private const int LIFESTEAL_PERIOD_TICKS = 1;
        private const float LIFESTEAL_SHARE = 0.5f;
        private const float MAX_HEALTH = 100f;
        private const float ATTACKER_HEALTH = 50f;
        private const float LOW_TARGET_HEALTH = 10f;
        private const float HIT = 10f;
        private const uint TARGET_ID = 1u;
        private const uint FIRST_ATTACKER_ID = 2u;
        private const uint SECOND_ATTACKER_ID = 3u;
        private const uint EARLIER_BATCH = 7u;
        private const uint LATER_BATCH = 8u;
        private const ushort DAMAGE_EFFECT_ID = 1;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private StatusDefinition _lifesteal;
        private SimulationTestHost _simulation;

        private GameContext Game => _world.Game;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CreateDefinitions());
            Game.ReplaceSimulationTick((int)TICK);
            _simulation = new SimulationTestHost(_world.Contexts)
                .With<IWorld>(_world)
                .With(_catalog);

            _simulation.StartOnly(typeof(HealthFeature));
        }

        [TearDown]
        public void TearDown()
        {
            _simulation.Dispose();
            _world.Dispose();
            Object.DestroyImmediate(_catalog);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TwoLethalHitsInOneTick_TheEarlierBatchTakesTheRemainingHealth(bool isCreatedInBatchOrder)
        {
            GameEntity target = CreateCombatant(TARGET_ID, LOW_TARGET_HEALTH);
            GameEntity first = CreateCombatant(FIRST_ATTACKER_ID, ATTACKER_HEALTH);
            GameEntity second = CreateCombatant(SECOND_ATTACKER_ID, ATTACKER_HEALTH);
            GiveLifesteal(first);
            GiveLifesteal(second);

            if (isCreatedInBatchOrder)
            {
                RequestDamage(first, target, HIT, EARLIER_BATCH);
                RequestDamage(second, target, HIT, LATER_BATCH);
            }
            else
            {
                RequestDamage(second, target, HIT, LATER_BATCH);
                RequestDamage(first, target, HIT, EARLIER_BATCH);
            }

            _simulation.RunTick();

            Assert.That(target.isDead, Is.True);
            Assert.That(first.health.Current, Is.EqualTo(ATTACKER_HEALTH + LOW_TARGET_HEALTH * LIFESTEAL_SHARE), "ранняя пачка списала весь остаток");
            Assert.That(second.health.Current, Is.EqualTo(ATTACKER_HEALTH), "поздней пачке списывать уже нечего");
        }

        [Test]
        public void Overkill_ReturnsLifestealOnlyFromTheHealthActuallyTaken()
        {
            GameEntity target = CreateCombatant(TARGET_ID, LOW_TARGET_HEALTH);
            GameEntity attacker = CreateCombatant(FIRST_ATTACKER_ID, ATTACKER_HEALTH);
            GiveLifesteal(attacker);
            const float OVERKILL_HIT = 40f;

            RequestDamage(attacker, target, OVERKILL_HIT, EARLIER_BATCH);
            _simulation.RunTick();

            Assert.That(attacker.health.Current, Is.EqualTo(ATTACKER_HEALTH + LOW_TARGET_HEALTH * LIFESTEAL_SHARE));
        }

        [Test]
        public void LethalHitAndHealInOneTick_TheTargetStaysDead()
        {
            GameEntity target = CreateCombatant(TARGET_ID, LOW_TARGET_HEALTH);
            GameEntity attacker = CreateCombatant(FIRST_ATTACKER_ID, ATTACKER_HEALTH);
            const float HEAL = 50f;

            Game.CreateEntity().AddHealRequest(TARGET_ID, TARGET_ID, HEAL);
            RequestDamage(attacker, target, HIT, EARLIER_BATCH);
            _simulation.RunTick();

            Assert.That(target.isDead, Is.True, "лечение идёт после урона и не поднимает добитого");
            Assert.That(target.health.Current, Is.Zero);
        }

        [Test]
        public void HealAndNonLethalHitInOneTick_BothApply()
        {
            GameEntity target = CreateCombatant(TARGET_ID, ATTACKER_HEALTH);
            GameEntity attacker = CreateCombatant(FIRST_ATTACKER_ID, ATTACKER_HEALTH);
            const float HEAL = 30f;

            Game.CreateEntity().AddHealRequest(TARGET_ID, TARGET_ID, HEAL);
            RequestDamage(attacker, target, HIT, EARLIER_BATCH);
            _simulation.RunTick();

            Assert.That(target.health.Current, Is.EqualTo(ATTACKER_HEALTH - HIT + HEAL));
        }

        [Test]
        public void SourceKilledInTheSameTick_GetsNoLifesteal()
        {
            GameEntity vampire = CreateCombatant(FIRST_ATTACKER_ID, LOW_TARGET_HEALTH);
            GameEntity enemy = CreateCombatant(SECOND_ATTACKER_ID, ATTACKER_HEALTH);
            GiveLifesteal(vampire);

            RequestDamage(vampire, enemy, HIT, EARLIER_BATCH);
            RequestDamage(enemy, vampire, HIT, LATER_BATCH);
            _simulation.RunTick();

            Assert.That(enemy.health.Current, Is.EqualTo(ATTACKER_HEALTH - HIT), "удар погибшего в том же тике проходит");
            Assert.That(vampire.isDead, Is.True);
            Assert.That(vampire.health.Current, Is.Zero, "мёртвому вампиризм здоровья не возвращает");
        }

        [Test]
        public void IndirectLethalDamage_KillsWithoutASource()
        {
            GameEntity target = CreateCombatant(TARGET_ID, LOW_TARGET_HEALTH);
            GameEntity request = Game.CreateEntity();

            request.AddDamageRequest(TARGET_ID, 0u, HIT, CombatSourceKind.Environment, 0, 0, 0, TICK, EARLIER_BATCH, true);
            _simulation.RunTick();

            Assert.That(target.isDead, Is.True);
            Assert.That(target.deathTick.Value, Is.EqualTo(TICK));
        }

        private CombatCatalogData CreateDefinitions()
        {
            _lifesteal = StatusDefinition.Create(LIFESTEAL_STATUS_ID, LIFESTEAL_TICKS, LIFESTEAL_PERIOD_TICKS)
                .WithStackScope(StatusStackScope.PerSource)
                .WithLastingEffects(new LifestealLastingEffectData(LIFESTEAL_SHARE));

            return new CombatCatalogData(
                new AbilityDefinition[0],
                new[] { _lifesteal },
                new StatDefinition[0],
                new DamageTypeDefinition[0],
                new WeaponDefinition[0],
                new ProjectileDefinition[0],
                health: new HealthDefinition()
            );
        }

        /// <remarks>У каждого бойца своя PvP-команда со взаимным PvP: урон между ними разрешён.</remarks>
        private GameEntity CreateCombatant(uint networkId, float health)
        {
            GameEntity entity = Game.CreateEntity();
            float3 position = new float3(networkId, MovementTestWorld.GROUND_HEIGHT, 0f);

            entity.AddNetworkId(networkId);
            entity.isPlayer = true;
            entity.AddPosition(position);
            entity.AddSpawnPosition(position);
            entity.AddRotation(quaternion.identity);
            entity.AddVelocity(float3.zero);
            entity.AddDirection(float3.zero);
            entity.AddHealth(health, MAX_HEALTH);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddRespawnAtTick(0u);
            entity.AddTeamId((byte)networkId);
            entity.AddPvPEnabled(true);
            entity.AddCombatActionState(CombatActionStateMachine.Idle);
            entity.AddCombatStatuses(default(CombatStatusBuffer));

            return entity;
        }

        private void GiveLifesteal(GameEntity carrier)
        {
            StatusApplier.Apply(carrier, _lifesteal, carrier.networkId.Value, 1f, TICK);
        }

        private void RequestDamage(GameEntity source, GameEntity target, float amount, uint batchId)
        {
            Game.CreateEntity().AddDamageRequest(
                target.networkId.Value,
                source.networkId.Value,
                amount,
                CombatSourceKind.Action,
                (ushort)CombatActionId.CreatureAttack,
                DAMAGE_EFFECT_ID,
                0,
                TICK,
                batchId,
                false
            );
        }
    }
}
