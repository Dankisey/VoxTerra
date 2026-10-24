using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.Movement;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class RangedMovementTests
    {
        private const string GOBLIN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const string CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string ATTACK_STATE_KEY = "Attack";
        private const float START_DISTANCE = 10f;
        private const float CLOSE_DISTANCE = 3f;
        private const float FAR_DISTANCE = 30f;
        private const float CAUGHT_UP_DISTANCE = 1.5f;
        private const float FLEE_SPEED_SHARE = 1f;
        private const float BACK_OFF_SPEED_SHARE = 0.5f;
        private const uint AFTER_RELEASE_WATCH_TICKS = 45u;
        private const float TURNED_AWAY_MAXIMUM_DOT = -0.9f;
        private const float PLAYER_RADIUS = 0.4f;
        private const float PLAYER_HEIGHT = 1.9375f;
        private const float PLAYER_HEALTH = 100f;
        private const byte PLAYER_TEAM = 0;
        private const float FACING_MINIMUM_DOT = 0.99f;
        private const float TOLERANCE = 0.001f;
        private const int START_WAIT_TICKS = 40;
        private const int MAX_VISITED_NODES = 1000;
        private const int SEARCHES_PER_TICK = 8;
        private const int WORLD_SEED = 92821;
        private const uint START_TICK = 100u;
        private const uint OTHER_DECISION_START_TICK = 120u;
        private const int LEDGE_RISE = 8;
        private const int LEDGE_SHOT_WAIT_TICKS = 180;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobSpeciesDefinition _goblin;
        private MobSettings _settings;
        private PathSearchSettings _searchSettings;
        private ParallelPathfinder _pathfinder;
        private SimulationTestHost _simulation;
        private MobEntityFactory _mobs;
        private NetworkIdAllocator _networkIds;
        private uint _tick;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly TrackedProjectileTargetingFinder _trackedProjectileTargetingFinder = new TrackedProjectileTargetingFinder();
        private readonly MovementStep _movementStep = new MovementStep();
        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(CATALOG_PATH);
            _goblin = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(GOBLIN_PATH);
            Assert.That(_catalog, Is.Not.Null, CATALOG_PATH);
            Assert.That(_goblin, Is.Not.Null, GOBLIN_PATH);
            Assert.That(_catalog.Definitions.ActionById(_goblin.Attacks[0].Action.Id), Is.SameAs(_goblin.Attacks[0].Action));
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_goblin);
            _searchSettings = ScriptableObject.CreateInstance<PathSearchSettings>();
            _searchSettings.ApplyForTests(MAX_VISITED_NODES, SEARCHES_PER_TICK);
            _pathfinder = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph);
            _networkIds = new NetworkIdAllocator(_world.Contexts);
            _mobs = new MobEntityFactory(_world.Contexts, _networkIds, _catalog, _settings);
            _simulation = StartSimulation();
            StartAtTick(START_TICK);
        }

        [TearDown]
        public void TearDown()
        {
            _simulation.Dispose();
            _pathfinder.Dispose();
            _world.Dispose();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_searchSettings);
        }

        [Test]
        public void DrawingGoblin_BacksOffFacingTheApproachingPlayerAndCompletesOneShot()
        {
            float3 feet = new GroundPositionFinder().At(0.5f, 0.5f);
            GameEntity goblin = _mobs.Create(_goblin, new MobSpawn(feet, 0f));
            GameEntity player = CreatePlayer(feet + math.forward() * START_DISTANCE);
            WaitForWindup(goblin);
            CombatActionState started = goblin.combatActionState.Value;
            Assert.That(goblin.hasMobSight, Is.True);
            Assert.That(goblin.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
            uint releaseTick = started.ActionStartedAtTick + (uint)_goblin.Attacks[0].Action.WindupTicks;
            uint lastActiveTick = releaseTick + (uint)_goblin.Attacks[0].Action.ActiveTicks - 1u;
            float maximumBackOffSpeed = _goblin.MoveSpeed * BACK_OFF_SPEED_SHARE;
            bool sawBackOff = false;
            IGroup<GameEntity> projectiles = _world.Game.GetGroup(GameMatcher.Projectile);
            Assert.That(projectiles.count, Is.Zero, "Drawing has not released the arrow yet");

            while (_tick < lastActiveTick)
            {
                player.ReplacePosition(goblin.position.Value + math.forward() * CLOSE_DISTANCE);
                RunTick();
                CombatActionState action = goblin.combatActionState.Value;
                Assert.That(action.ActionId, Is.EqualTo((ushort)CombatActionId.CreatureAttack));
                Assert.That(action.ActionInstanceId, Is.EqualTo(started.ActionInstanceId), "Closing distance does not cancel or restart drawing");
                Assert.That(action.DefinitionId, Is.EqualTo(started.DefinitionId));
                Assert.That(goblin.combatActionTarget.Value, Is.EqualTo(player.networkId.Value));

                if (_tick < releaseTick)
                    Assert.That(goblin.hasMobAimPoint, Is.True, "While drawing, the archer keeps its aim point");

                float3 forward = math.mul(goblin.rotation.Value, math.forward());
                float speed = math.length(goblin.velocity.Value.xz);
                bool isBackingOff = _tick < releaseTick && speed > TOLERANCE;

                if (isBackingOff)
                {
                    sawBackOff = true;
                    Assert.That(math.dot(forward, DirectionTo(goblin, player)), Is.GreaterThanOrEqualTo(FACING_MINIMUM_DOT), "While drawing, the body faces the enemy instead of turning toward retreat");
                    Assert.That(math.dot(goblin.direction.Value, forward), Is.LessThan(0f), "Movement intent points backward");
                    Assert.That(math.dot(goblin.velocity.Value, forward), Is.LessThan(0f), "The body actually moves backward");
                    Assert.That(speed, Is.LessThanOrEqualTo(maximumBackOffSpeed + TOLERANCE), "While drawing, back off no faster than the retreat share");
                }

                Assert.That(projectiles.count, Is.EqualTo(_tick < releaseTick ? 0 : 1), "One start releases exactly one arrow on the scheduled tick");
            }

            Assert.That(sawBackOff, Is.True, "The mob must actually back away while drawing");
            Assert.That(projectiles.count, Is.EqualTo(1));
            TrackedProjectileCombatTargetingData targeting = _trackedProjectileTargetingFinder.TargetingOf(_goblin.Attacks[0].Action);
            GameEntity arrow = projectiles.GetEntities()[0];
            Assert.That(targeting.Projectile.name, Is.EqualTo("Arrow"));
            Assert.That(arrow.projectile.DefinitionId, Is.EqualTo(targeting.Projectile.Id));
            Assert.That(arrow.projectile.SourceNetworkId, Is.EqualTo(goblin.networkId.Value));
            Assert.That(arrow.projectile.SpawnTick, Is.EqualTo(releaseTick));
        }

        [Test]
        public void DrawingGoblin_BacksOffSlowlyThenTurnsItsBackAndRunsAwayAfterRelease()
        {
            float3 feet = new GroundPositionFinder().At(0.5f, 0.5f);
            GameEntity goblin = _mobs.Create(_goblin, new MobSpawn(feet, 0f));
            GameEntity player = CreatePlayer(feet + math.forward() * START_DISTANCE);
            WaitForWindup(goblin);
            CombatActionState started = goblin.combatActionState.Value;
            uint releaseTick = started.ActionStartedAtTick + (uint)_goblin.Attacks[0].Action.WindupTicks;
            uint lastWatchedTick = releaseTick + AFTER_RELEASE_WATCH_TICKS;
            float fastestWhileDrawing = 0f;
            float fastestAfterRelease = 0f;
            float3 chaseDirection = math.forward();

            while (_tick < lastWatchedTick)
            {
                player.ReplacePosition(goblin.position.Value + chaseDirection * CLOSE_DISTANCE);
                RunTick();
                float speed = math.length(goblin.velocity.Value.xz);

                if (_tick < releaseTick)
                    fastestWhileDrawing = math.max(fastestWhileDrawing, speed);
                else
                    fastestAfterRelease = math.max(fastestAfterRelease, speed);
            }

            float backOffSpeed = _goblin.MoveSpeed * BACK_OFF_SPEED_SHARE;
            float fleeSpeed = _goblin.MoveSpeed * FLEE_SPEED_SHARE;
            float3 forward = math.mul(goblin.rotation.Value, math.forward());

            Assert.That(fastestWhileDrawing, Is.GreaterThan(TOLERANCE), "While drawing, the archer still backs away");
            Assert.That(fastestWhileDrawing, Is.LessThanOrEqualTo(backOffSpeed + TOLERANCE), "While drawing, back off no faster than the retreat share, like a player with a drawn bow");
            Assert.That(fastestAfterRelease, Is.EqualTo(fleeSpeed).Within(TOLERANCE), "After release, flee at the fleeing share");
            Assert.That(math.dot(forward, DirectionTo(goblin, player)), Is.LessThanOrEqualTo(TURNED_AWAY_MAXIMUM_DOT), "When fleeing, face away from the enemy");
            Assert.That(goblin.combatActionState.Value.ActionInstanceId, Is.EqualTo(started.ActionInstanceId), "No new shot between 2 and 6 m");
        }

        [Test]
        public void CaughtUpGoblin_FacesThePlayerAndShootsWhileBackingOff()
        {
            float3 feet = new GroundPositionFinder().At(0.5f, 0.5f);
            GameEntity goblin = _mobs.Create(_goblin, new MobSpawn(feet, 0f));
            GameEntity player = CreatePlayer(feet + math.forward() * CAUGHT_UP_DISTANCE);
            float maximumBackOffSpeed = _goblin.MoveSpeed * BACK_OFF_SPEED_SHARE;
            bool hasStartedShot = false;

            for (int index = 0; index < START_WAIT_TICKS && hasStartedShot == false; index++)
            {
                player.ReplacePosition(goblin.position.Value + math.forward() * CAUGHT_UP_DISTANCE);
                RunTick();
                float speed = math.length(goblin.velocity.Value.xz);
                hasStartedShot = goblin.combatActionState.Value.PhaseIndex == (byte)CombatActionPhase.Windup;

                Assert.That(speed, Is.LessThanOrEqualTo(maximumBackOffSpeed + TOLERANCE), "A cornered archer backs away instead of fleeing");
            }

            float3 forward = math.mul(goblin.rotation.Value, math.forward());

            Assert.That(hasStartedShot, Is.True, "A cornered archer fights back by shooting");
            Assert.That(math.dot(forward, DirectionTo(goblin, player)), Is.GreaterThanOrEqualTo(FACING_MINIMUM_DOT), "A cornered archer faces the enemy");
        }

        [TestCase(START_TICK)]
        [TestCase(OTHER_DECISION_START_TICK)]
        public void DrawingGoblin_FinishesItsShotBeforeChasingThePlayerOutsideTheFiringBand(uint initialTick)
        {
            StartAtTick(initialTick);
            float3 feet = new GroundPositionFinder().At(0.5f, 0.5f);
            GameEntity goblin = _mobs.Create(_goblin, new MobSpawn(feet, 0f));
            GameEntity player = CreatePlayer(feet + math.forward() * START_DISTANCE);
            WaitForWindup(goblin);
            CombatActionState started = goblin.combatActionState.Value;
            uint releaseTick = started.ActionStartedAtTick + (uint)_goblin.Attacks[0].Action.WindupTicks;
            float3 drawingPosition = goblin.position.Value;
            player.ReplacePosition(drawingPosition + math.forward() * FAR_DISTANCE);
            IGroup<GameEntity> projectiles = _world.Game.GetGroup(GameMatcher.Projectile);

            while (_tick < releaseTick)
            {
                RunTick();
                CombatActionState action = goblin.combatActionState.Value;
                Assert.That(action.ActionInstanceId, Is.EqualTo(started.ActionInstanceId));
                Assert.That(action.DefinitionId, Is.EqualTo(started.DefinitionId));
                Assert.That(goblin.combatActionTarget.Value, Is.EqualTo(player.networkId.Value));

                if (_tick < releaseTick)
                {
                    Assert.That(goblin.hasMobMoveGoal, Is.False, "The target moved beyond 16 m, but no chase intent appears before release");
                    Assert.That(math.length(goblin.velocity.Value.xz), Is.LessThanOrEqualTo(TOLERANCE), "Do not run forward while drawing the bow");
                    Assert.That(math.distance(goblin.position.Value, drawingPosition), Is.LessThanOrEqualTo(TOLERANCE));
                }

                Assert.That(projectiles.count, Is.EqualTo(_tick < releaseTick ? 0 : 1), "The arrow appears exactly on the scheduled release tick");
            }

            Assert.That(projectiles.count, Is.EqualTo(1));
            GameEntity arrow = projectiles.GetEntities()[0];
            TrackedProjectileCombatTargetingData targeting = _trackedProjectileTargetingFinder.TargetingOf(_goblin.Attacks[0].Action);
            Assert.That(arrow.projectile.DefinitionId, Is.EqualTo(targeting.Projectile.Id));
            Assert.That(arrow.projectile.SourceNetworkId, Is.EqualTo(goblin.networkId.Value));
            Assert.That(arrow.projectile.SpawnTick, Is.EqualTo(releaseTick));
        }

        [Test]
        public void GoblinOnShortLedge_RetreatsToTheEdgeThenShootsFromTheAvailableDistance()
        {
            int ground = (int)MovementTestWorld.GROUND_HEIGHT;
            _world.PlaceBlocksInBox(new int3(-2, ground, -3), new int3(2, ground + LEDGE_RISE - 1, 3), BlockType.Stone);
            _world.AddAirLayerAbove();
            _world.BuildPathGraph();
            float3 feet = new float3(0.5f, ground + LEDGE_RISE, 0.5f);
            GameEntity goblin = _mobs.Create(_goblin, new MobSpawn(feet, 0f));
            CreatePlayer(feet + math.forward() * CLOSE_DISTANCE);
            IGroup<GameEntity> projectiles = _world.Game.GetGroup(GameMatcher.Projectile);

            for (int index = 0; index < LEDGE_SHOT_WAIT_TICKS && projectiles.count == 0; index++)
                RunTick();

            Assert.That(goblin.position.Value.z, Is.LessThan(feet.z - 1f), "The ledge has room to retreat: do not stop in the starting cell");
            Assert.That(goblin.position.Value.y, Is.EqualTo(feet.y).Within(TOLERANCE), "Retreat must not knock the archer off the ledge");
            Assert.That(projectiles.count, Is.EqualTo(1), "When 6 m is unreachable on the ledge, shoot from the available distance instead of waiting forever");
            Assert.That(math.distance(goblin.position.Value.xz, feet.xz + new float2(0f, CLOSE_DISTANCE)), Is.LessThan(6f));
        }

        [TestCase(PathFailure.Unreachable, 0f, true)]
        [TestCase(PathFailure.Unreachable, 3f, false)]
        [TestCase(PathFailure.NodeLimit, 0f, false)]
        [TestCase(PathFailure.None, 0f, false)]
        public void CloseGoblin_OnlyShootsAfterAnUnreachablePathToItsCurrentMoveGoal(PathFailure failure, float oldGoalOffset, bool expectsShot)
        {
            float3 feet = new GroundPositionFinder().At(0.5f, 0.5f);
            GameEntity goblin = _mobs.Create(_goblin, new MobSpawn(feet, 0f));
            GameEntity player = CreatePlayer(feet + math.forward() * CLOSE_DISTANCE);
            float3 retreatGoal = player.position.Value - math.forward() * START_DISTANCE;
            goblin.ReplaceMobBehaviourState(_goblin.Behaviour.IndexOfKey(ATTACK_STATE_KEY), _tick, _tick);
            goblin.AddMobTarget(player.networkId.Value, player.position.Value, _tick, false);
            goblin.AddMobSight(player.networkId.Value, player.position.Value);
            goblin.AddMobMoveGoal(retreatGoal, FLEE_SPEED_SHARE, 0.5f, false);
            goblin.AddPath(new[] { new PathWaypoint { Feet = feet, Move = PathMove.Walk } }, retreatGoal + new float3(oldGoalOffset, 0f, 0f), false, failure, 1, _tick);
            goblin.isMobArrived = true;
            _world.Game.ReplaceSimulationTick((int)_tick);
            new ResolveCharacterCapabilitiesSystem(_world.Contexts, _catalog,
                characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                windupTrackingDependency: _testComposition.Get<WindupTracking>()
            ).Execute();
            MobBrain brain = new MobBrain();
            WorldSeed seed = new WorldSeed();
            seed.Assign(WORLD_SEED, default);

            new DecideMobBehaviourSystem(_world.Contexts, _settings, brain, seed,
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
            ).Execute();

            Assert.That(goblin.hasMobAttackSelfRequest, Is.EqualTo(expectsShot), "An old path and budget exhaustion do not prove retreat is blocked");
            Assert.That(goblin.hasMobMoveGoal, Is.True, "The retreat goal remains after an allowed shot");
        }

        [Test]
        public void GoblinsElevenAndTwenty_OnTheReportedLedgeBothRetreatAndShoot()
        {
            int ground = (int)MovementTestWorld.GROUND_HEIGHT;
            const int REPORTED_LEDGE_RISE = 6;
            _world.PlaceBlocksInBox(new int3(32, ground, -6), new int3(35, ground + REPORTED_LEDGE_RISE - 1, 0), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(33, ground, 1), new int3(35, ground + REPORTED_LEDGE_RISE - 1, 6), BlockType.Stone);
            _world.AddAirLayerAbove();
            _world.BuildPathGraph();
            float height = ground + REPORTED_LEDGE_RISE;
            CreatePlayer(new float3(34.7890129f, height, -0.3961691f));
            float3 firstFeet = new float3(33.505146f, height, -3.235144f);
            float3 secondFeet = new float3(33.9232025f, height, 2.9336822f);
            GameEntity first = _mobs.Create(_goblin, new MobSpawn(firstFeet, 0f));
            GameEntity second = _mobs.Create(_goblin, new MobSpawn(secondFeet, math.PI));
            first.ReplaceNetworkId(11u);
            second.ReplaceNetworkId(20u);
            IGroup<GameEntity> projectiles = _world.Game.GetGroup(GameMatcher.Projectile);
            bool firstShot = false;
            bool secondShot = false;

            for (int index = 0; index < LEDGE_SHOT_WAIT_TICKS && (firstShot == false || secondShot == false); index++)
            {
                RunTick();

                foreach (GameEntity arrow in projectiles.GetEntities())
                {
                    firstShot |= arrow.projectile.SourceNetworkId == first.networkId.Value;
                    secondShot |= arrow.projectile.SourceNetworkId == second.networkId.Value;
                }
            }

            Assert.That(math.distance(first.position.Value.xz, firstFeet.xz), Is.GreaterThan(1f), "11 uses the free part of the platform");
            Assert.That(math.distance(second.position.Value.xz, secondFeet.xz), Is.GreaterThan(1f), "20 uses the free part of the platform");
            Assert.That(first.position.Value.y, Is.EqualTo(height).Within(TOLERANCE));
            Assert.That(second.position.Value.y, Is.EqualTo(height).Within(TOLERANCE));
            Assert.That(firstShot, Is.True, "11 shoots after reaching the partial retreat endpoint");
            Assert.That(secondShot, Is.True, "20 shoots after retreating into the normal band");
        }

        private SimulationTestHost StartSimulation()
        {
            WorldSeed seed = new WorldSeed();
            seed.Assign(WORLD_SEED, default);
            SimulationTestHost simulation = new SimulationTestHost(_world.Contexts)
                .With<IWorld>(_world)
                .With(_world.MovementSettings)
                .With(_catalog)
                .With(_settings)
                .With(_searchSettings)
                .With(_pathfinder)
                .With(seed)
                .With<ICombatHistory>(new CombatHistory())
                .With(new MobBrain())
                .With(new PackEntityFactory(_world.Contexts, _networkIds))
                .With<IPackGroupRelations>(new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>()));

            simulation.StartWithout(typeof(MobSpawnFeature));

            return simulation;
        }

        private void StartAtTick(uint tick)
        {
            _tick = tick;
            _world.Game.ReplaceSimulationTick((int)tick);
        }

        private GameEntity CreatePlayer(float3 feet)
        {
            GameEntity player = _world.Game.CreateEntity();
            player.AddNetworkId(_networkIds.Allocate());
            player.isPlayer = true;
            player.AddPosition(feet);
            player.AddRotation(quaternion.identity);
            player.AddCapsuleShape(PLAYER_RADIUS, PLAYER_HEIGHT);
            player.AddBodyHitbox(_world.MovementSettings.PlayerHitbox);
            player.AddHealth(PLAYER_HEALTH, PLAYER_HEALTH);
            player.AddTeamId(PLAYER_TEAM);

            return player;
        }

        private float3 DirectionTo(GameEntity goblin, GameEntity player)
        {
            float3 toPlayer = player.position.Value - goblin.position.Value;
            toPlayer.y = 0f;

            return toPlayer / math.sqrt(math.lengthsq(toPlayer));
        }

        private void WaitForWindup(GameEntity goblin)
        {
            for (int index = 0; index < START_WAIT_TICKS; index++)
            {
                RunTick();
                bool isDrawing = goblin.combatActionState.Value.PhaseIndex == (byte)CombatActionPhase.Windup;

                if (isDrawing)
                    return;
            }

            Assert.Fail("The real goblin graph did not start drawing at 10 m");
        }

        private void RunTick()
        {
            _simulation.RunTick();
            _tick = (uint)_world.Game.simulationTick.Value;
        }
    }
}
