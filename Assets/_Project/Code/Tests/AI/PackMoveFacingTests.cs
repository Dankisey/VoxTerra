using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;
using _Project.Code.Shared.Gameplay.Features.MobSteering.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.MobSteering;
using _Project.Code.Shared.Gameplay.Features.Navigation;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class PackMoveFacingTests
    {
        private const ushort SPECIES_ID = 1;
        private const uint START_TICK = 100u;
        private const int SETTLE_TICKS = 30;
        private const int OBSERVE_TICKS = 30;
        private const int RETREAT_START_TICKS = 10;
        private const int DECISION_TICKS = 3;
        private const float GROUND_HEIGHT = 11f;
        private const float FAR_DISTANCE = 40f;
        private const float NEAR_DISTANCE = 2f;
        private const float WAIT_DISTANCE = 4f;
        private const float ROUTE_OFFSET = 20f;
        private const float RETREAT_SPEED_SHARE = 0.4f;
        private const float MIN_FACING_DOT = 0.99f;
        private const float MIN_RUNNING_SHARE = 0.9f;
        private const float MIN_PROGRESS = 2f;
        private const float MIN_RETREAT_PROGRESS = 0.5f;
        private const float MOVEMENT_EPSILON = 0.0001f;
        private const float PLAYER_RADIUS = 0.4f;
        private const float PLAYER_HEALTH = 100f;
        private const byte PLAYER_TEAM = 0;

        private readonly IWorld _world = new FlatWorld();

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private MobBehaviourDefinition _behaviour;
        private MobSpeciesDefinition _species;
        private MobSettings _settings;
        private MovementSettings _movementSettings;
        private NetworkIdAllocator _networkIds;
        private MobEntityFactory _mobs;
        private PackEntityFactory _packs;
        private ResolveCharacterCapabilitiesSystem _capabilities;
        private ApplyMoveDirectionSystem _move;
        private MoveWithVoxelCollisionSystem _collision;
        private MarkGroundedSystem _grounded;
        private RotateTowardsMoveDirectionSystem _rotate;
        private DecideMobBehaviourSystem _decide;
        private SteerMobsAlongPathsSystem _steer;
        private uint _tick;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly MovementStep _movementStep = new MovementStep();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PackMoveFacingTests()
        {
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)START_TICK);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _behaviour = _mobBehaviourDefaults.CreateWolf(null);
            _species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, null).WithFaction(MobFaction.Creatures);
            _species.ApplyBehaviourForAuthoring(_behaviour);
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_species);
            _movementSettings = ScriptableObject.CreateInstance<MovementSettings>();
            _networkIds = new NetworkIdAllocator(_contexts);
            _mobs = new MobEntityFactory(_contexts, _networkIds, _catalog, _settings);
            _packs = new PackEntityFactory(_contexts, _networkIds);
            _capabilities = new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                windupTrackingDependency: _testComposition.Get<WindupTracking>()
            );
            _move = new ApplyMoveDirectionSystem(_contexts, movementStepDependency: _testComposition.Get<MovementStep>());
            _collision = new MoveWithVoxelCollisionSystem(_contexts, _world, _movementSettings,
                movementBodyReaderDependency: _testComposition.Get<MovementBodyReader>(),
                stepUpRulesDependency: _testComposition.Get<StepUpRules>(),
                swimStepDependency: _testComposition.Get<SwimStep>(),
                waterDepthDependency: new WaterDepth()
            );
            _grounded = new MarkGroundedSystem(_contexts, _world);
            _rotate = new RotateTowardsMoveDirectionSystem(_contexts, _movementSettings, _catalog,
                mobTurnRulesDependency: _testComposition.Get<MobTurnRules>(),
                movementStepDependency: _testComposition.Get<MovementStep>(),
                wallFinderDependency: _testComposition.Get<WallFinder>(),
                grabActionFinderDependency: new GrabActionFinder()
            );
            _decide = new DecideMobBehaviourSystem(_contexts, _settings, new MobBrain(), new WorldSeed(),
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
            _steer = new SteerMobsAlongPathsSystem(_contexts, _world, _settings,
                flightGoalRulesDependency: _testComposition.Get<FlightGoalRules>(),
                mobPathMathDependency: _testComposition.Get<MobPathMath>()
            );
            _tick = START_TICK;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_movementSettings);
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_behaviour);
            Object.DestroyImmediate(_catalog);
        }

        [TestCase(0f)]
        [TestCase(ROUTE_OFFSET)]
        public void DistantWaitingCreature_FacesItsRouteInsteadOfRunningSideways(float firstLegZ)
        {
            GameEntity wolf = SpawnWaitingWolf(FAR_DISTANCE, 0f, out GameEntity player);
            SetRoute(wolf, new float3(ROUTE_OFFSET, 0f, firstLegZ));
            float3 start = wolf.position.Value;
            RunTicks(wolf, player, SETTLE_TICKS);
            float minFacingDot = 1f;
            float minSpeedShare = 1f;
            int sidewaysRunTicks = 0;

            for (int tick = 0; tick < OBSERVE_TICKS; tick++)
            {
                Tick(wolf, player);
                float facingDot = FacingAlongDirection(wolf);
                float speedShare = math.length(wolf.direction.Value);
                minFacingDot = math.min(minFacingDot, facingDot);
                minSpeedShare = math.min(minSpeedShare, speedShare);
                bool runsSideways = facingDot < MIN_FACING_DOT && speedShare >= MIN_RUNNING_SHARE;

                if (runsSideways)
                    sidewaysRunTicks++;
            }

            Assert.That(StateKeyOf(wolf), Is.EqualTo(MobBehaviourDefaults.WAIT_ATTACK));
            Assert.That(wolf.hasMobLookGoal, Is.True);
            Assert.That(minFacingDot, Is.GreaterThanOrEqualTo(MIN_FACING_DOT), "After turning, the body follows the sideways path segment");
            Assert.That(wolf.mobLookGoal.WhileMoving, Is.False, "Approaching along a path does not keep facing a distant enemy");
            Assert.That(sidewaysRunTicks, Is.Zero, "The mismatch must not persist at full speed");
            Assert.That(minSpeedShare, Is.GreaterThanOrEqualTo(MIN_RUNNING_SHARE), "Checks actual running, not stopping");
            Assert.That(math.distance(start.xz, wolf.position.Value.xz), Is.GreaterThan(MIN_PROGRESS));
        }

        [Test]
        public void NearbyWaitingCreature_RetreatsBackwardAtNoMoreThanFortyPercent()
        {
            GameEntity wolf = SpawnWaitingWolf(NEAR_DISTANCE, 0f, out GameEntity player);
            SetDirectRoute(wolf);
            float3 start = wolf.position.Value;
            int retreatTicks = 0;

            for (int tick = 0; tick < SETTLE_TICKS + OBSERVE_TICKS; tick++)
            {
                Tick(wolf, player);
                float speedShare = math.length(wolf.direction.Value);
                Assert.That(speedShare, Is.LessThanOrEqualTo(RETREAT_SPEED_SHARE + MOVEMENT_EPSILON));

                if (speedShare <= MOVEMENT_EPSILON)
                    continue;

                retreatTicks++;
                Assert.That(wolf.mobLookGoal.WhileMoving, Is.True);
                Assert.That(FacingTheEnemy(wolf, player), Is.GreaterThanOrEqualTo(MIN_FACING_DOT));
                Assert.That(math.dot(Unit(wolf.direction.Value.xz), Unit(player.position.Value.xz - wolf.position.Value.xz)), Is.LessThanOrEqualTo(-MIN_FACING_DOT));
            }

            Assert.That(retreatTicks, Is.GreaterThan(0), "The wolf actually retreated");
            Assert.That(start.z - wolf.position.Value.z, Is.GreaterThan(MIN_RETREAT_PROGRESS));
        }

        [Test]
        public void WaitingAtTheDesiredDistance_StopsAndFacesTheEnemy()
        {
            GameEntity wolf = SpawnWaitingWolf(WAIT_DISTANCE, math.PI, out GameEntity player);
            float3 start = wolf.position.Value;

            RunTicks(wolf, player, SETTLE_TICKS);

            Assert.That(StateKeyOf(wolf), Is.EqualTo(MobBehaviourDefaults.WAIT_ATTACK));
            Assert.That(wolf.hasMobMoveGoal, Is.False);
            Assert.That(wolf.hasMobLookGoal, Is.True);
            Assert.That(wolf.direction.Value, Is.EqualTo(float3.zero));
            Assert.That(math.distance(start, wolf.position.Value), Is.LessThanOrEqualTo(MOVEMENT_EPSILON));
            Assert.That(FacingTheEnemy(wolf, player), Is.GreaterThanOrEqualTo(MIN_FACING_DOT));
        }

        [Test]
        public void RetreatBecomesDistantApproach_UpdatesTheLookFlagAndTurnsAlongTheRoute()
        {
            GameEntity wolf = SpawnWaitingWolf(NEAR_DISTANCE, 0f, out GameEntity player);
            SetDirectRoute(wolf);
            RunTicks(wolf, player, RETREAT_START_TICKS);
            Assert.That(wolf.mobLookGoal.WhileMoving, Is.True, "The initial retreat keeps facing the enemy");
            Assert.That(wolf.direction.Value.z, Is.LessThan(-MOVEMENT_EPSILON));
            player.ReplacePosition(wolf.position.Value + new float3(0f, 0f, FAR_DISTANCE));
            RunTicks(wolf, player, DECISION_TICKS);
            SetRoute(wolf, new float3(ROUTE_OFFSET, 0f, ROUTE_OFFSET));

            RunTicks(wolf, player, SETTLE_TICKS);

            Assert.That(StateKeyOf(wolf), Is.EqualTo(MobBehaviourDefaults.WAIT_ATTACK));
            Assert.That(wolf.mobLookGoal.WhileMoving, Is.False, "The old retreat flag does not survive a new approach decision");
            Assert.That(FacingAlongDirection(wolf), Is.GreaterThanOrEqualTo(MIN_FACING_DOT));
            Assert.That(math.length(wolf.direction.Value), Is.GreaterThanOrEqualTo(MIN_RUNNING_SHARE));
        }

        private GameEntity SpawnWaitingWolf(float enemyDistance, float yaw, out GameEntity player)
        {
            GameEntity pack = _packs.Create();
            GameEntity wolf = _mobs.Create(_species, new MobSpawn(new float3(0f, GROUND_HEIGHT, 0f), yaw).WithPack(pack.packId.Value));
            int wait = _behaviour.IndexOfKey(MobBehaviourDefaults.WAIT_ATTACK);
            wolf.ReplaceMobBehaviourState(wait, START_TICK, START_TICK);
            player = SpawnPlayer(wolf.position.Value + new float3(0f, 0f, enemyDistance));
            Tick(wolf, player);
            Assert.That(StateKeyOf(wolf), Is.EqualTo(MobBehaviourDefaults.WAIT_ATTACK), "The pack has not received an attack turn yet");
            Assert.That(wolf.hasMobTarget, Is.True);

            return wolf;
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

        private void SetRoute(GameEntity wolf, float3 firstOffset)
        {
            float3 start = wolf.position.Value;
            float3 goal = wolf.mobMoveGoal.Point;
            PathWaypoint[] waypoints =
            {
                new PathWaypoint { Feet = start, Move = PathMove.Walk },
                new PathWaypoint { Feet = start + firstOffset, Move = PathMove.Walk },
                new PathWaypoint { Feet = goal, Move = PathMove.Walk }
            };
            wolf.ReplacePath(waypoints, goal, true, PathFailure.None, 0, _tick);
        }

        private void SetDirectRoute(GameEntity wolf)
        {
            float3 goal = wolf.mobMoveGoal.Point;
            PathWaypoint[] waypoints =
            {
                new PathWaypoint { Feet = wolf.position.Value, Move = PathMove.Walk },
                new PathWaypoint { Feet = goal, Move = PathMove.Walk }
            };
            wolf.ReplacePath(waypoints, goal, true, PathFailure.None, 0, _tick);
        }

        private void RunTicks(GameEntity wolf, GameEntity player, int count)
        {
            for (int tick = 0; tick < count; tick++)
                Tick(wolf, player);
        }

        private void Tick(GameEntity wolf, GameEntity player)
        {
            _tick++;
            _contexts.game.ReplaceSimulationTick((int)_tick);
            _capabilities.Execute();
            _move.Execute();
            _collision.Execute();
            _grounded.Execute();
            _rotate.Execute();
            wolf.ReplaceMobSight(player.networkId.Value, player.position.Value);
            _decide.Execute();
            _steer.Execute();
        }

        private string StateKeyOf(GameEntity wolf)
        {
            return _behaviour.StateAt(wolf.mobBehaviourState.StateIndex).Key;
        }

        private float FacingAlongDirection(GameEntity wolf)
        {
            float3 forward = math.mul(wolf.rotation.Value, math.forward());

            return math.dot(Unit(forward.xz), Unit(wolf.direction.Value.xz));
        }

        private float FacingTheEnemy(GameEntity wolf, GameEntity player)
        {
            float3 forward = math.mul(wolf.rotation.Value, math.forward());

            return math.dot(Unit(forward.xz), Unit(player.position.Value.xz - wolf.position.Value.xz));
        }

        private float2 Unit(float2 vector)
        {
            float length = math.length(vector);

            return length > MOVEMENT_EPSILON ? vector / length : float2.zero;
        }

        private sealed class FlatWorld : IWorld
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
