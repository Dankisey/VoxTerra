using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.Gameplay.Features.MobSteering.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Gameplay.Features.Navigation.Systems;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Movement;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.MobSteering;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Navigation;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobSteeringTests
    {
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const string BAT_PATH = "Assets/_Project/Settings/Mobs/Species/Bat.asset";
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int SURFACE = MovementTestWorld.FLAT_SURFACE_HEIGHT;
        private const uint FIRST_TICK = 100u;
        private const float FULL_SPEED = 1f;
        private const float STOP_DISTANCE = 0.5f;
        private const float CHASE_STOP_DISTANCE = 1.2f;
        private const int MAX_VISITED_NODES = 1000;
        private const int SEARCHES_PER_TICK = 8;
        private const int WALK_TICKS = 300;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobSettings _settings;
        private PathSearchSettings _pathSearch;
        private ParallelPathfinder _pathfinder;
        private MobEntityFactory _mobs;
        private MobSpeciesDefinition _wolf;
        private Systems _systems;
        private uint _tick;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly StrikeVolumeFinder _strikeVolumeFinder;
        private readonly ActionEventRecorder _actionEventRecorder = new ActionEventRecorder(actionEventRulesDependency: new ActionEventRules());
        private readonly ActionEventRules _actionEventRules = new ActionEventRules();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobSteeringTests()
        {
            _bodyHitboxFinder = _testComposition.Get<BodyHitboxFinder>();
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _strikeVolumeFinder = _testComposition.Get<StrikeVolumeFinder>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _wolf = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(WOLF_PATH);
            Assert.That(_wolf, Is.Not.Null, WOLF_PATH);

            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_wolf);
            _pathSearch = ScriptableObject.CreateInstance<PathSearchSettings>();
            _pathSearch.ApplyForTests(MAX_VISITED_NODES, SEARCHES_PER_TICK);
            _pathfinder = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph);
            _mobs = new MobEntityFactory(_world.Contexts, new NetworkIdAllocator(_world.Contexts), _catalog, _settings);

            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_world.Contexts, _catalog,
                characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                windupTrackingDependency: _testComposition.Get<WindupTracking>()
            );
            _systems = new Systems();
            _systems.Add(capabilities);
            _systems.Add(new AdvanceMobActionsSystem(_world.Contexts, _catalog, _settings,
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(),
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    windupTrackingDependency: _testComposition.Get<WindupTracking>(),
                    bodyHitboxFinder: _bodyHitboxFinder,
                    combatHitQuery: _combatHitQuery,
                    strikeVolumeFinder: _strikeVolumeFinder,
                    actionEventRules: _actionEventRules,
                    actionEventRecorder: _actionEventRecorder
                ));
            _systems.Add(capabilities);
            _systems.Add(new ApplyMoveDirectionSystem(_world.Contexts, movementStepDependency: _testComposition.Get<MovementStep>()));
            _systems.Add(new ApplyJumpSystem(_world.Contexts, movementStepDependency: _testComposition.Get<MovementStep>()));
            _systems.Add(new ApplyGravitySystem(_world.Contexts, _world, _world.MovementSettings,
                    flightStepDependency: _testComposition.Get<FlightStep>(),
                    movementBodyReaderDependency: _testComposition.Get<MovementBodyReader>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    stepUpRulesDependency: _testComposition.Get<StepUpRules>(),
                    swimStepDependency: _testComposition.Get<SwimStep>(),
                    waterDepthDependency: new WaterDepth()
                ));
            _systems.Add(new MoveWithVoxelCollisionSystem(_world.Contexts, _world, _world.MovementSettings, movementStepDependency: _testComposition.Get<MovementStep>()));
            _systems.Add(new MarkGroundedSystem(_world.Contexts, _world));
            _systems.Add(new RotateTowardsMoveDirectionSystem(_world.Contexts, _world.MovementSettings, _catalog,
                    mobTurnRulesDependency: _testComposition.Get<MobTurnRules>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    wallFinderDependency: _testComposition.Get<WallFinder>(),
                    grabActionFinderDependency: new GrabActionFinder()
                ));
            _systems.Add(new FindRequestedPathsSystem(_world.Contexts, _pathfinder, _pathSearch, _settings,
                    flightGoalRulesDependency: _testComposition.Get<FlightGoalRules>()
                ));
            _systems.Add(new SteerMobsAlongPathsSystem(_world.Contexts, _world, _settings,
                    flightGoalRulesDependency: _testComposition.Get<FlightGoalRules>(),
                    mobPathMathDependency: _testComposition.Get<MobPathMath>()
                ));
            _systems.Initialize();
            _tick = FIRST_TICK;
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _pathfinder.Dispose();
            _world.Dispose();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_pathSearch);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void Wolf_WalksAroundAWallToItsGoal()
        {
            _world.PlaceBlocksInBox(new int3(4, GROUND, -6), new int3(4, GROUND + 2, 6), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 goal = new float3(9.5f, GROUND, 0.5f);
            wolf.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE, false);

            RunTicks(WALK_TICKS);

            Assert.That(wolf.isMobArrived, Is.True, "The werewolf never arrived");
            Assert.That(math.distance(wolf.position.Value.xz, goal.xz), Is.LessThan(STOP_DISTANCE + 0.3f));
            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND).Within(0.01f));
        }

        [Test]
        public void Wolf_JumpsTheGapOnItsPath()
        {
            int jumpBlocks = _wolf.ToPathAgent().JumpBlocks;
            const int takeoffX = 2;
            int landingX = takeoffX + jumpBlocks;

            _world.PlaceBlocksInBox(new int3(takeoffX + 1, SURFACE - 4, -32), new int3(landingX - 1, SURFACE, 63), BlockType.Air);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 goal = new float3(landingX + 4.5f, GROUND, 0.5f);
            wolf.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE, false);
            float highest = wolf.position.Value.y;

            for (int index = 0; index < WALK_TICKS; index++)
            {
                RunTicks(1);
                highest = math.max(highest, wolf.position.Value.y);

            }

            Assert.That(highest, Is.GreaterThan(GROUND + 0.5f), "Crossed the gap without jumping");
            Assert.That(wolf.isMobArrived, Is.True, "The werewolf did not reach the point beyond the gap");
            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND).Within(0.01f), "Fell into the trench instead of jumping");
        }

        [Test]
        public void UnreachableGoal_StopsAtTheNearestPlace_WithoutSearchingAgainAndAgain()
        {
            _world.PlaceBlocksInBox(new int3(3, SURFACE - 4, -32), new int3(8, SURFACE, 63), BlockType.Air);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(12.5f, GROUND, 0.5f), FULL_SPEED, STOP_DISTANCE, false);

            RunTicks(60);
            uint firstFoundAtTick = wolf.path.FoundAtTick;
            RunTicks(WALK_TICKS);

            Assert.That(wolf.path.ReachesGoal, Is.False);
            Assert.That(wolf.isMobArrived, Is.True, "Unable to get closer counts as arrived");
            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND).Within(0.01f), "Fell into the trench");
            Assert.That(wolf.path.FoundAtTick, Is.EqualTo(firstFoundAtTick), "A mob stopped at the edge searches again");
        }

        [Test]
        public void GoalAboveTheGround_CountsAsReachedUnderIt()
        {
            _world.AddAirLayerAbove();
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(6.5f, GROUND + 5f, 0.5f), FULL_SPEED, STOP_DISTANCE, false);

            RunTicks(WALK_TICKS);

            Assert.That(wolf.isMobArrived, Is.True, "Standing below the target without counting as arrived");
            Assert.That(math.distance(wolf.position.Value.xz, new float2(6.5f, 0.5f)), Is.LessThan(STOP_DISTANCE + 0.3f));
        }

        [Test]
        public void Wolf_JumpsOntoATwoBlockLedge()
        {
            _world.PlaceBlocksInBox(new int3(4, GROUND, -32), new int3(12, GROUND + 1, 63), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 goal = new float3(7.5f, GROUND + 2, 0.5f);
            wolf.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE, false);

            RunTicks(WALK_TICKS);

            Assert.That(wolf.path.ReachesGoal, Is.True, "The path has no ledge jump");
            Assert.That(wolf.isMobArrived, Is.True, "Did not climb onto the ledge");
            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND + 2).Within(0.01f));
        }

        [TestCase(4.5f, CHASE_STOP_DISTANCE)]
        [TestCase(5.5f, CHASE_STOP_DISTANCE)]
        [TestCase(7.5f, STOP_DISTANCE)]
        public void Wolf_ClimbsATwoBlockLedge_WithOneJump(float targetX, float stopDistance)
        {
            _world.PlaceBlocksInBox(new int3(4, GROUND, -32), new int3(12, GROUND + 1, 63), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(targetX, GROUND + 2, 0.5f), FULL_SPEED, stopDistance, false);
            float takeoffSpeed = _wolf.JumpSpeed * 0.5f;
            int jumps = 0;
            bool wasGrounded = wolf.isGrounded;

            for (int index = 0; index < WALK_TICKS; index++)
            {
                RunTicks(1);
                bool hasTakenOff = wasGrounded && wolf.isGrounded == false && wolf.velocity.Value.y > takeoffSpeed;

                if (hasTakenOff)
                    jumps++;

                wasGrounded = wolf.isGrounded;
            }

            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND + 2).Within(0.01f), "Did not climb onto the ledge");
            Assert.That(jumps, Is.EqualTo(1), "Jumped onto the ledge more than once");
        }

        [TestCase(6.5f, 4.5f)]
        [TestCase(2.5f, 4.5f)]
        [TestCase(4.5f, 2.5f)]
        public void Wolf_TurnsAroundAWallCorner_WithoutCatchingOnIt(float startZ, float targetZ)
        {
            _world.PlaceBlocksInBox(new int3(4, GROUND, 0), new int3(5, GROUND + 2, 8), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(3.5f, GROUND, startZ));
            float3 goal = new float3(8.5f, GROUND, targetZ);
            wolf.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE, false);
            RunTicks(5);
            Assert.That(wolf.hasPath, Is.True, "The initial path was not found");
            uint firstFoundAtTick = wolf.path.FoundAtTick;

            RunTicks(WALK_TICKS);

            Assert.That(wolf.isMobArrived, Is.True, "Did not get around the corner");
            Assert.That(wolf.path.FoundAtTick, Is.EqualTo(firstFoundAtTick), "Hit the corner and searched again");
        }

        [Test]
        public void GoalOnALedgeRightAbove_IsNotReachedFromBelow()
        {
            _world.PlaceBlocksInBox(new int3(3, GROUND, -32), new int3(12, GROUND + 1, 63), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(1.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(3.5f, GROUND + 2, 0.5f), FULL_SPEED, CHASE_STOP_DISTANCE, false);
            RunTicks(WALK_TICKS);

            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND + 2).Within(0.01f), "Standing below the target or flying up instead of jumping onto the ledge");
        }

        [Test]
        public void Bat_CrossesALowlandToAGoalBelowItsFlightHeight()
        {
            MobSpeciesDefinition bat = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(BAT_PATH);
            _settings.AddSpeciesForAuthoring(bat);
            _world.PlaceBlocksInBox(new int3(3, SURFACE - 3, -32), new int3(12, SURFACE, 63), BlockType.Air);
            GameEntity flyer = _mobs.Create(bat, new MobSpawn(new float3(0.5f, GROUND, 0.5f), 0f));
            RunTicks(2);
            float3 goal = new float3(9.5f, GROUND - 4, 0.5f);
            flyer.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE, false);

            RunTicks(WALK_TICKS);

            Assert.That(math.distance(flyer.position.Value.xz, goal.xz), Is.LessThan(STOP_DISTANCE + 0.5f), "Did not reach the point above the low ground");
            Assert.That(flyer.isMobArrived, Is.True);
        }

        [Test]
        public void ThreeBlockLedge_IsOutOfTheWolfsReach()
        {
            _world.PlaceBlocksInBox(new int3(4, GROUND, -32), new int3(12, GROUND + 2, 63), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(7.5f, GROUND + 3, 0.5f), FULL_SPEED, STOP_DISTANCE, false);

            RunTicks(WALK_TICKS);

            Assert.That(wolf.path.ReachesGoal, Is.False);
            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND).Within(0.01f), "Climbed into a forbidden area");
        }

        [Test]
        public void Wolf_StandsWithoutAGoal()
        {
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 start = wolf.position.Value;

            RunTicks(30);

            Assert.That(math.distance(wolf.position.Value.xz, start.xz), Is.LessThan(0.001f));
            Assert.That(wolf.direction.Value, Is.EqualTo(float3.zero));
        }

        [Test]
        public void FollowingASlowlyWalkingTarget_DoesNotStutter()
        {
            const float targetSpeed = 1f;
            const int ticks = 360;
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 target = new float3(3.5f, GROUND, 0.5f);
            wolf.AddMobMoveGoal(target, FULL_SPEED, CHASE_STOP_DISTANCE, false);
            float maxShareChange = _wolf.Acceleration / _wolf.MoveSpeed * SimulationTime.TICK_DELTA + 0.0001f;
            float previousShare = 0f;
            bool wasMoving = false;
            int startsAndStops = 0;

            for (int index = 0; index < ticks; index++)
            {
                target.z += targetSpeed * SimulationTime.TICK_DELTA;
                wolf.ReplaceMobMoveGoal(target, FULL_SPEED, CHASE_STOP_DISTANCE, false);
                RunTicks(1);

                float share = wolf.mobSteering.SpeedShare;
                bool isMoving = share > 0f;

                if (isMoving != wasMoving)
                    startsAndStops++;

                Assert.That(share - previousShare, Is.LessThanOrEqualTo(maxShareChange), "Acceleration exceeds the configured rate");
                previousShare = share;
                wasMoving = isMoving;
            }

            Assert.That(startsAndStops, Is.LessThanOrEqualTo(4), "The werewolf jerks while following a slow target");
            Assert.That(math.distance(wolf.position.Value.xz, target.xz), Is.LessThan(CHASE_STOP_DISTANCE + _wolf.RestartMargin + 0.5f));
        }

        [Test]
        public void RetreatAfterRunning_KeepsTheEnemyAheadAndLimitsBackwardSpeed()
        {
            const float RETREAT_SHARE = 0.4f;
            const float FAR_DISTANCE = 20f;
            const float ENEMY_DISTANCE = 5f;
            const float TOLERANCE = 0.0001f;
            const int RUN_TICKS = 30;
            const int RETREAT_TICKS = 90;
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(wolf.position.Value + new float3(0f, 0f, FAR_DISTANCE), FULL_SPEED, STOP_DISTANCE, false);
            RunTicks(RUN_TICKS);
            Assert.That(math.length(wolf.direction.Value), Is.GreaterThan(FULL_SPEED - TOLERANCE), "The wolf was actually running before retreat");
            float3 enemy = wolf.position.Value + new float3(0f, 0f, ENEMY_DISTANCE);
            wolf.AddMobLookGoal(enemy, true);
            wolf.ReplaceMobMoveGoal(wolf.position.Value - new float3(0f, 0f, FAR_DISTANCE), RETREAT_SHARE, STOP_DISTANCE, false);
            int retreatTicks = 0;

            for (int tick = 0; tick < RETREAT_TICKS; tick++)
            {
                RunTicks(1);
                bool isRetreating = wolf.direction.Value.z < -TOLERANCE;

                if (isRetreating == false)
                    continue;

                retreatTicks++;
                Assert.That(math.length(wolf.direction.Value), Is.LessThanOrEqualTo(RETREAT_SHARE + TOLERANCE), "Retreat must not retain the previous running speed");
                float3 forward = math.mul(wolf.rotation.Value, math.forward());
                Assert.That(forward.z, Is.GreaterThan(FULL_SPEED - TOLERANCE), "The wolf keeps facing the enemy");
            }

            Assert.That(retreatTicks, Is.GreaterThan(0), "The wolf actually retreated");
            Assert.That(math.length(wolf.direction.Value), Is.GreaterThan(RETREAT_SHARE - TOLERANCE), "Retreat speed is not reduced by leftover turning speed");
        }

        [TestCase(6.5f, 6.5f)]
        [TestCase(2.5f, 9.5f)]
        [TestCase(9.5f, 2.5f)]
        public void Troll_TurnsAroundAWallCorner_WithoutShakingItsCourse(float startZ, float targetZ)
        {
            const float TURN_NOISE = 0.002f;
            MobSpeciesDefinition trollSpecies = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>("Assets/_Project/Settings/Mobs/Species/Troll.asset");
            _settings.AddSpeciesForAuthoring(trollSpecies);
            _world.PlaceBlocksInBox(new int3(6, GROUND, -4), new int3(8, GROUND + 4, 6), BlockType.Stone);
            GameEntity troll = _mobs.Create(trollSpecies, new MobSpawn(new float3(1.5f, GROUND, startZ), 0f));
            RunTicks(2);
            troll.AddMobMoveGoal(new float3(14.5f, GROUND, targetZ), FULL_SPEED, STOP_DISTANCE, false);
            float previousYaw = MovementStepYaw(troll);
            float previousTurn = 0f;
            int reversals = 0;
            System.Text.StringBuilder trace = new System.Text.StringBuilder();

            for (int tick = 0; tick < WALK_TICKS * 2; tick++)
            {
                RunTicks(1);
                float yaw = MovementStepYaw(troll);
                float turn = Mathf.DeltaAngle(previousYaw * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                bool isTurning = Mathf.Abs(turn) > TURN_NOISE;
                bool isReversal = isTurning && Mathf.Abs(previousTurn) > TURN_NOISE && Mathf.Sign(turn) != Mathf.Sign(previousTurn);

                if (isReversal)
                {
                    reversals++;
                    trace.Append(" t" + tick + " pos" + troll.position.Value.xz + " dir" + troll.direction.Value.xz);
                }

                if (isTurning)
                    previousTurn = turn;

                previousYaw = yaw;
            }

            Assert.That(troll.isMobArrived, Is.True, "Did not get around the corner");
            Assert.That(reversals, Is.LessThanOrEqualTo(2), "Heading oscillated:" + trace);
        }

        [TestCase(3f, 4f)]
        [TestCase(5f, 6f)]
        [TestCase(2.5f, 2f)]
        public void Troll_ChasingATargetThatCirclesIt_DoesNotShakeItsCourse(float radius, float speed)
        {
            const float TURN_NOISE = 0.002f;
            const float CHASE_STOP = 3f;
            MobSpeciesDefinition trollSpecies = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>("Assets/_Project/Settings/Mobs/Species/Troll.asset");
            _settings.AddSpeciesForAuthoring(trollSpecies);
            GameEntity troll = _mobs.Create(trollSpecies, new MobSpawn(new float3(0.5f, GROUND, 0.5f), 0f));
            RunTicks(2);
            float angle = 0f;
            float previousYaw = MovementStepYaw(troll);
            float previousTurn = 0f;
            int reversals = 0;
            System.Text.StringBuilder trace = new System.Text.StringBuilder();

            for (int tick = 0; tick < WALK_TICKS * 2; tick++)
            {
                angle += speed / radius * SimulationTime.TICK_DELTA;
                float3 center = troll.position.Value;
                float3 target = center + new float3(math.sin(angle) * radius, 0f, math.cos(angle) * radius);
                target.y = GROUND;
                troll.ReplaceMobMoveGoal(target, FULL_SPEED, CHASE_STOP, false);

                if (troll.hasMobLookGoal)
                    troll.ReplaceMobLookGoal(target, false);
                else
                    troll.AddMobLookGoal(target, false);

                RunTicks(1);
                float yaw = MovementStepYaw(troll);
                float turn = Mathf.DeltaAngle(previousYaw * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                bool isTurning = Mathf.Abs(turn) > TURN_NOISE;
                bool isReversal = isTurning && Mathf.Abs(previousTurn) > TURN_NOISE && Mathf.Sign(turn) != Mathf.Sign(previousTurn);

                if (isReversal)
                {
                    reversals++;
                    trace.Append(" t" + tick + " dir" + troll.direction.Value.xz + " turn" + turn.ToString("F3"));
                }

                if (isTurning)
                    previousTurn = turn;

                previousYaw = yaw;
            }

            Assert.That(reversals, Is.LessThanOrEqualTo(2), "Heading oscillated:" + trace);
        }

        private float MovementStepYaw(GameEntity mob)
        {
            float3 forward = math.mul(mob.rotation.Value, math.forward());

            return math.atan2(forward.x, forward.z);
        }

        private GameEntity CreateWolf(float3 feet)
        {
            GameEntity wolf = _mobs.Create(_wolf, new MobSpawn(feet, 0f));
            RunTicks(2);

            return wolf;
        }

        private void RunTicks(int ticks)
        {
            for (int index = 0; index < ticks; index++)
            {
                _tick++;

                if (_world.Game.hasSimulationTick)
                    _world.Game.ReplaceSimulationTick((int)_tick);
                else
                    _world.Game.SetSimulationTick((int)_tick);

                _systems.Execute();
                _systems.Cleanup();
            }
        }
    }
}
