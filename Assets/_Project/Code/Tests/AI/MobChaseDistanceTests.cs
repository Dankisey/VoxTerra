using System.Collections.Generic;
using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Gameplay.Features.Pack.Systems;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobChaseDistanceTests
    {
        private const ushort SPECIES_ID = 1;
        private const uint START_TICK = 100u;
        private const uint DECISION_STEP = 10u;
        private const float DEFAULT_CHASE_DISTANCE = 96f;
        private const float OUTSIDE_CHASE_DISTANCE = 96.01f;
        private const float CUSTOM_CHASE_DISTANCE = 32f;
        private const float NEAR_DISTANCE = 6f;
        private const float REMEMBERED_DISTANCE = 2f;
        private const float GROUND_HEIGHT = 11f;
        private const float HIGH_ABOVE = 200f;
        private const float PLAYER_RADIUS = 0.4f;
        private const float PLAYER_HEALTH = 100f;
        private const float MOVE_SPEED_SHARE = 1f;
        private const float STOP_DISTANCE = 1.2f;
        private const byte PLAYER_TEAM = 0;
        private const string BITE_NAME = "WolfBite";

        private readonly IWorld _world = new OpenWorld();
        private readonly MobBrain _brain = new MobBrain();

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private MobBehaviourDefinition _behaviour;
        private MobSpeciesDefinition _species;
        private MobSettings _settings;
        private NetworkIdAllocator _networkIds;
        private MobEntityFactory _mobs;
        private PackEntityFactory _packs;
        private ResolveCharacterCapabilitiesSystem _capabilities;
        private SenseMobTargetsSystem _sense;
        private DecideMobBehaviourSystem _decide;
        private RegisterPackTargetsSystem _alerts;
        private AssignPackAttackPermissionsSystem _permissions;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly MobBehaviourValidator _mobBehaviourValidator;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly MovementStep _movementStep = new MovementStep();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobChaseDistanceTests()
        {
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
            _mobBehaviourValidator = _testComposition.Get<MobBehaviourValidator>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        public enum TargetSource
        {
            Current,
            Sight,
            Attacker,
            Pack
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)START_TICK);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _behaviour = _mobBehaviourDefaults.CreateWolf(null);
            _species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, FindBite());
            _species.ApplyBehaviourForAuthoring(_behaviour);
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_species);
            _networkIds = new NetworkIdAllocator(_contexts);
            _mobs = new MobEntityFactory(_contexts, _networkIds, _catalog, _settings);
            _packs = new PackEntityFactory(_contexts, _networkIds);
            _capabilities = new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                windupTrackingDependency: _testComposition.Get<WindupTracking>()
            );
            _sense = new SenseMobTargetsSystem(_contexts, _world, _settings, _brain, _catalog,
                combatInvisibilityDependency: _testComposition.Get<CombatInvisibility>(),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobAttackerHistoryDependency: _testComposition.Get<MobAttackerHistory>(),
                mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                teamRelationDependency: _testComposition.Get<TeamRelation>(),
                voxelRaycastDependency: _testComposition.Get<VoxelRaycast>()
            );
            _decide = new DecideMobBehaviourSystem(_contexts, _settings, _brain, new WorldSeed(),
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
            );
            FactionPackGroupRelations relations = new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>());
            _alerts = new RegisterPackTargetsSystem(_contexts, _settings, _brain, relations,
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>(),
                teamRelationDependency: _testComposition.Get<TeamRelation>()
            );
            _permissions = new AssignPackAttackPermissionsSystem(_contexts, _settings, _brain, relations,
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>()
            );
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_behaviour);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void DefaultBehaviour_HasNinetySixMeterChaseDistance()
        {
            Assert.That(_behaviour.ChaseDistance, Is.EqualTo(DEFAULT_CHASE_DISTANCE));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void InvalidChaseDistance_IsRejectedByTheBehaviourValidator(float distance)
        {
            List<string> baselineErrors = new List<string>();
            _mobBehaviourValidator.Validate(_behaviour, "Wolf", baselineErrors);
            Assert.That(baselineErrors, Is.Empty, "The original graph must be valid");
            _behaviour.WithChaseDistance(distance);
            List<string> errors = new List<string>();
            _mobBehaviourValidator.Validate(_behaviour, "Wolf", errors);

            Assert.That(errors, Is.Not.Empty);
        }

        [TestCase(0f, DEFAULT_CHASE_DISTANCE, true)]
        [TestCase(DEFAULT_CHASE_DISTANCE, 0f, true)]
        [TestCase(0f, OUTSIDE_CHASE_DISTANCE, false)]
        [TestCase(60f, 60f, true)]
        [TestCase(68f, 68f, false)]
        public void KnownEnemy_UsesTheInclusiveHorizontalCircle(float offsetX, float offsetZ, bool remainsKnown)
        {
            GameEntity mob = SpawnMob();
            GameEntity player = AcquireEnemy(mob);
            player.ReplacePosition(mob.position.Value + new float3(offsetX, 0f, offsetZ));

            TickWithSight(START_TICK + DECISION_STEP);

            Assert.That(mob.hasMobSight, Is.EqualTo(remainsKnown));
            Assert.That(mob.hasMobTarget, Is.EqualTo(remainsKnown));

            if (remainsKnown == false)
                AssertStopped(mob);
        }

        [TestCase(CUSTOM_CHASE_DISTANCE, true)]
        [TestCase(32.01f, false)]
        public void ConfiguredChaseDistance_ChangesTheLimitUsedByTheSystems(float distance, bool remainsKnown)
        {
            _behaviour.WithChaseDistance(CUSTOM_CHASE_DISTANCE);
            Assert.That(_behaviour.ChaseDistance, Is.EqualTo(CUSTOM_CHASE_DISTANCE));
            GameEntity mob = SpawnMob();
            GameEntity player = AcquireEnemy(mob);
            player.ReplacePosition(mob.position.Value + new float3(0f, 0f, distance));

            TickWithSight(START_TICK + DECISION_STEP);

            Assert.That(mob.hasMobSight, Is.EqualTo(remainsKnown));
            Assert.That(mob.hasMobTarget, Is.EqualTo(remainsKnown));
        }

        [Test]
        public void KnownEnemyMoreThanNinetySixMetersAbove_IsStillSeenAndRemembered()
        {
            GameEntity mob = SpawnMob();
            GameEntity player = AcquireEnemy(mob);
            player.ReplacePosition(mob.position.Value + new float3(0f, HIGH_ABOVE, NEAR_DISTANCE));

            TickWithSight(START_TICK + DECISION_STEP);

            Assert.That(mob.hasMobSight, Is.True);
            Assert.That(mob.mobSight.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(mob.hasMobTarget, Is.True);
            Assert.That(mob.mobTarget.LastSeenPosition, Is.EqualTo(player.position.Value));
        }

        [TestCase(15f, true)]
        [TestCase(17f, false)]
        public void UnknownEnemy_StillNeedsTheInitialSixteenMeterSightRange(float distance, bool isDiscovered)
        {
            GameEntity mob = SpawnMob();
            SpawnPlayer(mob.position.Value + new float3(0f, 0f, distance));

            TickWithSight(START_TICK);

            Assert.That(mob.hasMobSight, Is.EqualTo(isDiscovered));
            Assert.That(mob.hasMobTarget, Is.EqualTo(isDiscovered));
        }

        [Test]
        public void DistantCurrentEnemy_WithANearLastSeenPoint_IsForgottenWithoutANewSight()
        {
            GameEntity mob = SpawnMob();
            GameEntity player = SpawnPlayer(mob.position.Value + new float3(0f, 0f, OUTSIDE_CHASE_DISTANCE));
            PrepareChase(mob);
            mob.ReplaceMobTarget(player.networkId.Value, RememberedPoint(mob), START_TICK - 1u, false);

            TickDecisionOnly(START_TICK);

            Assert.That(mob.hasMobTarget, Is.False, "The current enemy position takes priority over an old nearby point");
            AssertStopped(mob);
        }

        [TestCase(TargetSource.Sight)]
        [TestCase(TargetSource.Attacker)]
        [TestCase(TargetSource.Pack)]
        public void NearSourceMemory_CannotAcquireOrReacquireAnActuallyDistantEnemy(TargetSource source)
        {
            GameEntity pack = _packs.Create();
            GameEntity mob = SpawnMob(pack.packId.Value);
            GameEntity player = SpawnPlayer(mob.position.Value + new float3(0f, 0f, OUTSIDE_CHASE_DISTANCE));
            PrepareChase(mob);
            RememberFrom(source, mob, player, pack);
            _alerts.Execute();

            TickDecisionOnly(START_TICK);
            Assert.That(mob.hasMobTarget, Is.False, "Source " + source + " returned an enemy beyond chase range");
            AssertStopped(mob);
            TickDecisionOnly(START_TICK + DECISION_STEP);

            Assert.That(mob.hasMobTarget, Is.False, "A retained record must not restart pursuit");
            Assert.That(mob.hasMobIgnoredTarget, Is.False, "Distance does not require temporary ignoring");
        }

        [TestCase(TargetSource.Sight)]
        [TestCase(TargetSource.Attacker)]
        [TestCase(TargetSource.Pack)]
        public void NearSourceMemory_StillAcquiresAnEnemyInsideTheChaseRange(TargetSource source)
        {
            GameEntity pack = _packs.Create();
            GameEntity mob = SpawnMob(pack.packId.Value);
            GameEntity player = SpawnPlayer(mob.position.Value + new float3(0f, 0f, NEAR_DISTANCE));
            PrepareChase(mob);
            RememberFrom(source, mob, player, pack);
            _alerts.Execute();

            TickDecisionOnly(START_TICK);

            Assert.That(mob.hasMobTarget, Is.True, "Valid source " + source + " stopped working");
            Assert.That(mob.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
        }

        [TestCase(TargetSource.Current, false)]
        [TestCase(TargetSource.Sight, false)]
        [TestCase(TargetSource.Pack, false)]
        [TestCase(TargetSource.Current, true)]
        [TestCase(TargetSource.Sight, true)]
        [TestCase(TargetSource.Pack, true)]
        public void AttackQueue_UsesTheLiveEnemyDistanceDespiteANearStoredPoint(TargetSource source, bool isFar)
        {
            GameEntity pack = _packs.Create();
            GameEntity mob = SpawnMob(pack.packId.Value);
            float distance = isFar ? OUTSIDE_CHASE_DISTANCE : NEAR_DISTANCE;
            GameEntity player = SpawnPlayer(mob.position.Value + new float3(0f, 0f, distance));
            PrepareChase(mob);
            RememberFrom(source, mob, player, pack);
            _capabilities.Execute();

            _permissions.Execute();

            Assert.That(mob.hasPackAttackPermission, Is.EqualTo(isFar == false), "The queue used the old point from source " + source);
        }

        [Test]
        public void ExistingApproachPermission_IsRevokedWhenTheActualEnemyMovesBeyondTheLimit()
        {
            GameEntity pack = _packs.Create();
            GameEntity mob = SpawnMob(pack.packId.Value);
            GameEntity player = SpawnPlayer(mob.position.Value + new float3(0f, 0f, NEAR_DISTANCE));
            PrepareChase(mob);
            RememberFrom(TargetSource.Current, mob, player, pack);
            _capabilities.Execute();
            _permissions.Execute();
            Assert.That(mob.hasPackAttackPermission, Is.True, "There was a real approach permission initially");
            player.ReplacePosition(mob.position.Value + new float3(0f, 0f, OUTSIDE_CHASE_DISTANCE));
            _contexts.game.ReplaceSimulationTick((int)(START_TICK + 1u));

            _permissions.Execute();

            Assert.That(mob.hasPackAttackPermission, Is.False);
        }

        [Test]
        public void DistantKnownEnemy_DoesNotHideANewNearbyEnemyFromSight()
        {
            GameEntity mob = SpawnMob();
            GameEntity oldEnemy = AcquireEnemy(mob);
            oldEnemy.ReplacePosition(mob.position.Value + new float3(0f, 0f, OUTSIDE_CHASE_DISTANCE));
            GameEntity nearby = SpawnPlayer(mob.position.Value + new float3(0f, 0f, NEAR_DISTANCE));

            TickWithSight(START_TICK + DECISION_STEP);

            Assert.That(mob.mobSight.NetworkId, Is.EqualTo(nearby.networkId.Value));
            Assert.That(mob.mobTarget.NetworkId, Is.EqualTo(nearby.networkId.Value));
        }

        private GameEntity SpawnMob(uint packId = MobSpawn.NO_PACK)
        {
            GameEntity mob = _mobs.Create(_species, new MobSpawn(new float3(0f, GROUND_HEIGHT, 0f), 0f).WithPack(packId));
            int idle = _behaviour.IndexOfKey(MobBehaviourDefaults.IDLE);
            mob.ReplaceMobBehaviourState(idle, START_TICK, START_TICK);

            return mob;
        }

        private GameEntity SpawnPlayer(float3 feet)
        {
            GameEntity player = _contexts.game.CreateEntity();
            player.AddNetworkId(_networkIds.Allocate());
            player.isPlayer = true;
            player.AddPosition(feet);
            player.AddRotation(quaternion.identity);
            player.AddCapsuleShape(PLAYER_RADIUS, CharacterRigConstants.SHAPE_HEIGHT);
            player.AddHealth(PLAYER_HEALTH, PLAYER_HEALTH);
            player.AddTeamId(PLAYER_TEAM);
            player.AddCombatActionState(_combatActionStateMachine.Idle);
            player.AddCombatStatuses(default(CombatStatusBuffer));

            return player;
        }

        private GameEntity AcquireEnemy(GameEntity mob)
        {
            GameEntity player = SpawnPlayer(mob.position.Value + new float3(0f, 0f, NEAR_DISTANCE));
            TickWithSight(START_TICK);
            Assert.That(mob.hasMobSight, Is.True, "The scenario must start with real detection");
            Assert.That(mob.hasMobTarget, Is.True);
            Assert.That(mob.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));

            return player;
        }

        private void PrepareChase(GameEntity mob)
        {
            int chase = _behaviour.IndexOfKey(MobBehaviourDefaults.CHASE);
            mob.ReplaceMobBehaviourState(chase, START_TICK, START_TICK);
            mob.ReplaceMobMoveGoal(RememberedPoint(mob), MOVE_SPEED_SHARE, STOP_DISTANCE, false);
        }

        private void RememberFrom(TargetSource source, GameEntity mob, GameEntity player, GameEntity pack)
        {
            float3 point = RememberedPoint(mob);

            switch (source)
            {
                case TargetSource.Current:
                    mob.ReplaceMobTarget(player.networkId.Value, point, START_TICK - 1u, false);
                    break;

                case TargetSource.Sight:
                    mob.ReplaceMobSight(player.networkId.Value, point);
                    break;

                case TargetSource.Attacker:
                    RecordHit(mob, player.networkId.Value, point);
                    break;

                case TargetSource.Pack:
                    pack.ReplacePackTarget(player.networkId.Value, point, START_TICK, false);
                    break;
            }
        }

        private void RecordHit(GameEntity mob, uint attackerId, float3 point)
        {
            MobAttackerMemory hit = new MobAttackerMemory
            {
                NetworkId = attackerId,
                Position = point,
                LastKnownPositionTick = START_TICK,
                LastHitTick = START_TICK,
                IsProvoked = false
            };
            mob.ReplaceMobAttackers(new[] { hit }, 0u);
            mob.ReplaceMobAttackedBy(attackerId, point, START_TICK, false);
        }

        private void TickWithSight(uint tick)
        {
            _contexts.game.ReplaceSimulationTick((int)tick);
            _capabilities.Execute();
            _sense.Execute();
            _alerts.Execute();
            _permissions.Execute();
            _decide.Execute();
            _permissions.Cleanup();
        }

        private void TickDecisionOnly(uint tick)
        {
            _contexts.game.ReplaceSimulationTick((int)tick);
            _capabilities.Execute();
            _decide.Execute();
        }

        private void AssertStopped(GameEntity mob)
        {
            Assert.That(mob.hasMobMoveGoal, Is.False, "The decision kept the old movement goal");
            Assert.That(mob.hasMobLookGoal, Is.False);
            Assert.That(mob.hasMobAttackSelfRequest, Is.False);
        }

        private float3 RememberedPoint(GameEntity mob)
        {
            return mob.position.Value + new float3(0f, 0f, REMEMBERED_DISTANCE);
        }

        private CombatActionDefinition FindBite()
        {
            foreach (CombatActionDefinition action in _catalog.Definitions.Actions)
            {
                if (action != null && action.name == BITE_NAME)
                    return action;
            }

            Assert.Fail("The starter catalog has no WolfBite");

            return null;
        }

        private sealed class OpenWorld : IWorld
        {
            public BlockType GetBlock(int3 position)
            {
                return IsSolid(position) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 position)
            {
                return position.y < GROUND_HEIGHT;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
