using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Gameplay.Features.Pack.Systems;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Movement;
using Entitas;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobTargetLifetimeTests
    {
        private const ushort SPECIES_ID = 1;
        private const uint FIRST_TICK = 100u;
        private const uint DEATH_TICK = FIRST_TICK + 1u;
        private const uint POSTPONED_DECISION_TICK = FIRST_TICK + 30u;
        private const int TICKS_AFTER_RESPAWN = 40;
        private const float ORIGIN = 0.5f;
        private const float NEAR_DISTANCE = 8f;
        private const float FAR_DISTANCE = 28f;
        private const float APPROACH_DISTANCE = 4f;
        private const float PLAYER_HEALTH = 100f;
        private const byte PLAYER_TEAM = 0;
        private const float YAW_PLUS_Z = 0f;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobBehaviourDefinition _behaviour;
        private MobSpeciesDefinition _species;
        private MobSettings _settings;
        private NetworkIdAllocator _ids;
        private MobEntityFactory _mobs;
        private Systems _systems;
        private MarkDeadSystem _markDead;
        private RespawnDeadSystem _respawn;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly MovementStep _movementStep = new MovementStep();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobTargetLifetimeTests()
        {
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _behaviour = _mobBehaviourDefaults.CreateWolf(_mobBehaviourDefaults.FindReturnHomeShield(_catalog.Definitions));
            _species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, null);
            _species.ApplyBehaviourForAuthoring(_behaviour);
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_species);
            _ids = new NetworkIdAllocator(_world.Contexts);
            _mobs = new MobEntityFactory(_world.Contexts, _ids, _catalog, _settings);
            _markDead = new MarkDeadSystem(_world.Contexts, _catalog, combatActionStateMachine: _combatActionStateMachine);
            _respawn = new RespawnDeadSystem(_world.Contexts, _catalog,
                spawnProtectionGiverDependency: _testComposition.Get<SpawnProtectionGiver>(),
                combatActionStateMachine: _combatActionStateMachine
            );

            MobBrain brain = new MobBrain();
            _systems = new Systems()
                .Add(new NoticeMobAttackersSystem(_world.Contexts,
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                    teamRelationDependency: _testComposition.Get<TeamRelation>()
                ))
                .Add(new SenseMobTargetsSystem(_world.Contexts, _world, _settings, brain, _catalog,
                    combatInvisibilityDependency: _testComposition.Get<CombatInvisibility>(),
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    mobAttackerHistoryDependency: _testComposition.Get<MobAttackerHistory>(),
                    mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                    mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                    teamRelationDependency: _testComposition.Get<TeamRelation>(),
                    voxelRaycastDependency: _testComposition.Get<VoxelRaycast>()
                ))
                .Add(new RegisterPackTargetsSystem(_world.Contexts, _settings, brain, new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>()),
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                    packGroupRulesDependency: _testComposition.Get<PackGroupRules>(),
                    teamRelationDependency: _testComposition.Get<TeamRelation>()))
                .Add(new DecideMobBehaviourSystem(_world.Contexts, _settings, brain, new WorldSeed(),
                    bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>(),
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    mobAttackerHistoryDependency: _testComposition.Get<MobAttackerHistory>(),
                    mobAttackStarterDependency: _testComposition.Get<MobAttackStarter>(),
                    mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                    mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                    packAttackPermissionRulesDependency: _testComposition.Get<PackAttackPermissionRules>(),
                    teamRelationDependency: _testComposition.Get<TeamRelation>(),
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                    grabActionFinderDependency: new GrabActionFinder(),
                    strikeVolumeFinderDependency: _testComposition.Get<StrikeVolumeFinder>(),
                    movementStepDependency: _movementStep
                ));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _world.Dispose();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_behaviour);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void DeathBetweenDecisions_ClearsPersonalTargetImmediately()
        {
            GameEntity wolf = CreateWolf();
            GameEntity player = CreatePlayer(NEAR_DISTANCE, FAR_DISTANCE);
            Tick(FIRST_TICK);
            Assert.That(wolf.hasMobTarget, Is.True, "Control: the live player was detected first");
            PostponeDecision(wolf);
            player.ReplaceHealth(0f, PLAYER_HEALTH);

            Tick(DEATH_TICK);

            Assert.That(player.isDead, Is.True);
            Assert.That(wolf.hasMobTarget, Is.False, "Death must not wait for the next decision");
        }

        [Test]
        public void DeathBetweenDecisions_ClearsSavedSightImmediately()
        {
            GameEntity wolf = CreateWolf();
            GameEntity player = CreatePlayer(NEAR_DISTANCE, FAR_DISTANCE);
            Tick(FIRST_TICK);
            Assert.That(wolf.hasMobSight, Is.True, "Control: the live player was visible first");
            PostponeDecision(wolf);
            player.ReplaceHealth(0f, PLAYER_HEALTH);

            Tick(DEATH_TICK);

            Assert.That(wolf.hasMobSight, Is.False, "Old sight must not survive death");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FormerAttackerRespawnsOutsideSight_DoesNotRestoreAggression(bool hasPack)
        {
            GameEntity pack = hasPack ? new PackEntityFactory(_world.Contexts, _ids).Create() : null;
            uint packId = pack == null ? MobSpawn.NO_PACK : pack.packId.Value;
            GameEntity wolf = CreateWolf(packId);
            GameEntity player = CreatePlayer(-NEAR_DISTANCE, FAR_DISTANCE);
            uint playerId = player.networkId.Value;
            GameEntity damage = Hit(wolf, player);
            Tick(FIRST_TICK);
            damage.Destroy();
            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(playerId), "Control: a hit from behind triggers aggression");
            player.ReplaceHealth(0f, PLAYER_HEALTH);
            Tick(DEATH_TICK);
            uint respawnTick = player.respawnAtTick.Value;

            RunTicks(DEATH_TICK + 1u, respawnTick + (uint)TICKS_AFTER_RESPAWN);

            Assert.That(player.isDead, Is.False, "The real RespawnDeadSystem ran");
            Assert.That(player.networkId.Value, Is.EqualTo(playerId));
            Assert.That(wolf.hasMobTarget, Is.False, "An old hit does not reveal a live player beyond new detection range");
            Assert.That(wolf.hasMobSight, Is.False);

            if (hasPack)
                Assert.That(pack.hasPackTarget, Is.False, "Personal memory must not restore old pack aggression");
        }

        [Test]
        public void RespawnInSight_CanBeDiscoveredAgain()
        {
            GameEntity wolf = CreateWolf();
            GameEntity player = CreatePlayer(NEAR_DISTANCE, NEAR_DISTANCE);
            Tick(FIRST_TICK);
            player.ReplaceHealth(0f, PLAYER_HEALTH);
            Tick(DEATH_TICK);
            uint respawnTick = player.respawnAtTick.Value;

            RunTicks(DEATH_TICK + 1u, respawnTick + (uint)TICKS_AFTER_RESPAWN);

            Assert.That(player.isDead, Is.False);
            Assert.That(wolf.hasMobSight, Is.True, "A new life does not make the player invisible");
            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void RespawnBeforeNextAiPass_RequiresNewDiscovery(bool hasPack, bool isNearby)
        {
            GameEntity pack = hasPack ? new PackEntityFactory(_world.Contexts, _ids).Create() : null;
            uint packId = pack == null ? MobSpawn.NO_PACK : pack.packId.Value;
            GameEntity wolf = CreateWolf(packId);
            float respawnDistance = isNearby ? NEAR_DISTANCE : FAR_DISTANCE;
            GameEntity player = CreatePlayer(NEAR_DISTANCE, respawnDistance);
            Tick(FIRST_TICK);
            Assert.That(wolf.hasMobTarget, Is.True);

            uint respawnTick = KillAndRespawnWithoutAi(player, DEATH_TICK);
            RunTicks(respawnTick, respawnTick + (uint)TICKS_AFTER_RESPAWN);

            Assert.That(wolf.hasMobSight, Is.EqualTo(isNearby), "The first sight after death uses normal range");
            Assert.That(wolf.hasMobTarget, Is.EqualTo(isNearby));

            if (hasPack)
                Assert.That(pack.hasPackTarget, Is.EqualTo(isNearby));

            if (isNearby)
                Assert.That(wolf.mobTarget.LastSeenTick, Is.GreaterThanOrEqualTo(respawnTick));
        }

        [Test]
        public void AttackFromTheTickOfDeath_DoesNotSurviveRespawn()
        {
            GameEntity wolf = CreateWolf();
            GameEntity player = CreatePlayer(-NEAR_DISTANCE, FAR_DISTANCE);
            GameEntity damage = Hit(wolf, player);
            Tick(FIRST_TICK);
            damage.Destroy();
            uint respawnTick = KillAndRespawnWithoutAi(player, FIRST_TICK);

            RunTicks(respawnTick, respawnTick + (uint)TICKS_AFTER_RESPAWN);

            Assert.That(wolf.hasMobAttackedBy, Is.False, "A hit followed by death in the same tick also belongs to the old life");
            Assert.That(wolf.hasMobTarget, Is.False);
        }

        [Test]
        public void NewAttackAfterRespawn_CanRevealPlayerOutsideSight()
        {
            GameEntity wolf = CreateWolf();
            GameEntity player = CreatePlayer(-NEAR_DISTANCE, FAR_DISTANCE);
            GameEntity formerDamage = Hit(wolf, player);
            Tick(FIRST_TICK);
            formerDamage.Destroy();
            uint respawnTick = KillAndRespawnWithoutAi(player, DEATH_TICK);
            Tick(respawnTick);
            Assert.That(wolf.hasMobTarget, Is.False, "Old memory was cleared first");

            uint newAttackTick = respawnTick + 1u;
            GameEntity newDamage = Hit(wolf, player, newAttackTick);
            Tick(newAttackTick);
            newDamage.Destroy();
            RunTicks(newAttackTick + 1u, newAttackTick + (uint)TICKS_AFTER_RESPAWN);

            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(wolf.mobTarget.LastSeenTick, Is.GreaterThanOrEqualTo(newAttackTick));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AttackQueue_DoesNotUseMemoryOfThePreviousLife(bool usesPackMemory)
        {
            GameEntity pack = new PackEntityFactory(_world.Contexts, _ids).Create();
            GameEntity wolf = CreateWolf(pack.packId.Value);
            GameEntity player = CreatePlayer(APPROACH_DISTANCE, APPROACH_DISTANCE);
            Tick(FIRST_TICK);
            KillAndRespawnWithoutAi(player, DEATH_TICK);
            wolf.RemoveMobSight();
            wolf.isCanPerformCombatActions = true;

            if (usesPackMemory)
                wolf.RemoveMobTarget();
            else
                pack.RemovePackTarget();

            AssignPackAttackPermissionsSystem permissions = new AssignPackAttackPermissionsSystem(
                _world.Contexts, _settings, new MobBrain(), new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>()),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>()
            );
            permissions.Execute();

            Assert.That(wolf.hasPackAttackPermission, Is.False, "An old nearby point does not grant a turn for a new life");
        }

        private GameEntity CreateWolf(uint packId = MobSpawn.NO_PACK)
        {
            MobSpawn spawn = new MobSpawn(new GroundPositionFinder().At(ORIGIN, ORIGIN), YAW_PLUS_Z).WithPack(packId);

            return _mobs.Create(_species, spawn);
        }

        private GameEntity CreatePlayer(float distance, float respawnDistance)
        {
            GameEntity player = _world.Game.CreateEntity();
            player.isPlayer = true;
            player.AddNetworkId(_ids.Allocate());
            player.AddPosition(new GroundPositionFinder().At(ORIGIN, ORIGIN + distance));
            player.AddSpawnPosition(new GroundPositionFinder().At(ORIGIN, ORIGIN + respawnDistance));
            player.AddRotation(Unity.Mathematics.quaternion.identity);
            player.AddCapsuleShape(MovementTestWorld.CHARACTER_RADIUS, MovementTestWorld.CHARACTER_HEIGHT);
            player.AddHealth(PLAYER_HEALTH, PLAYER_HEALTH);
            player.AddDeathTick(0u);
            player.AddTeamId(PLAYER_TEAM);
            player.AddCombatActionState(_combatActionStateMachine.Idle);
            player.AddCombatStatuses(default(CombatStatusBuffer));

            return player;
        }

        private GameEntity Hit(GameEntity target, GameEntity source, uint tick = FIRST_TICK)
        {
            target.ReplaceHealth(target.health.Current - 1f, target.health.Max);
            GameEntity damage = _world.Game.CreateEntity();
            damage.AddDamageRequest(
                target.networkId.Value,
                source.networkId.Value,
                1f,
                CombatSourceKind.Action,
                (ushort)CombatActionId.Katana,
                0,
                0,
                tick,
                0u,
                false
            );
            damage.AddDamageApplied(1f, 1f);

            return damage;
        }

        private void PostponeDecision(GameEntity mob)
        {
            mob.ReplaceMobBehaviourState(mob.mobBehaviourState.StateIndex, mob.mobBehaviourState.EnteredAtTick, POSTPONED_DECISION_TICK);
        }

        private uint KillAndRespawnWithoutAi(GameEntity player, uint deathTick)
        {
            SetTick(deathTick);
            player.ReplaceHealth(0f, PLAYER_HEALTH);
            _markDead.Execute();
            uint respawnTick = player.respawnAtTick.Value;
            SetTick(respawnTick);
            _respawn.Execute();
            Assert.That(player.isDead, Is.False);

            return respawnTick;
        }

        private void RunTicks(uint firstTick, uint lastTick)
        {
            for (uint tick = firstTick; tick <= lastTick; tick++)
                Tick(tick);
        }

        private void Tick(uint tick)
        {
            SetTick(tick);
            _markDead.Execute();
            _respawn.Execute();
            _systems.Execute();
            _systems.Cleanup();
        }

        private void SetTick(uint tick)
        {
            if (_world.Game.hasSimulationTick)
                _world.Game.ReplaceSimulationTick((int)tick);
            else
                _world.Game.SetSimulationTick((int)tick);
        }
    }
}
