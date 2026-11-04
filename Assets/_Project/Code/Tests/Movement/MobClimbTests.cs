using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;
using _Project.Code.Shared.Gameplay.Features.MobSteering.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Gameplay.Features.Navigation.Systems;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Infrastructure;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.MobSteering;
using _Project.Code.Shared.Gameplay.Features.Navigation;
using _Project.Code.Shared.Gameplay.Features.Pack;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class MobClimbTests
    {
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int WALL_X = 4;
        private const int WALL_END_X = 12;
        private const int WALL_HALF_WIDTH = 14;
        private const int WALK_TICKS = 400;
        private const int GRAB_TICKS = 100;
        private const int STAGGER_TICKS = 60;
        private const int SEARCHES_PER_TICK = 8;
        private const int MAX_VISITED_NODES = 1000;
        private const int WORLD_MIN = -32;
        private const int WORLD_MAX = 63;
        private const uint FIRST_TICK = 100u;
        private const float STOP_DISTANCE = 0.4f;
        private const float TOLERANCE = 0.001f;
        private const float FULL_SPEED = 1f;
        private const float PLAYER_RADIUS = 0.4f;
        private const float PLAYER_HEIGHT = CharacterRigConstants.SHAPE_HEIGHT;
        private const float PLAYER_HEALTH = 100f;
        private const byte PLAYER_TEAM = 0;
        private const float VISIBLE_TARGET_DISTANCE = 2f;
        private const float TARGET_X = 7.5f;
        private const float TARGET_Z = 0.5f;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobSettings _settings;
        private PathSearchSettings _searchSettings;
        private ClimbSettings _climb;
        private ParallelPathfinder _pathfinder;
        private MobEntityFactory _mobs;
        private MobSpeciesDefinition _goblin;
        private Systems _systems;
        private uint _tick;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly ReplicatedChangeApplier _replicatedChangeApplier;
        private readonly ReplicatedComponentCatalog _replicatedComponentCatalog;
        private readonly MovementStep _movementStep = new MovementStep();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        public MobClimbTests()
        {
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _replicatedChangeApplier = _testComposition.Get<ReplicatedChangeApplier>();
            _replicatedComponentCatalog = _testComposition.Get<ReplicatedComponentCatalog>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _climb = ScriptableObject.CreateInstance<ClimbSettings>();
            _world.MovementSettings.ApplyClimbForAuthoring(_climb);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _goblin = _contentFinder.FindSpecies(MobSpeciesIds.GOBLIN_ARCHER);
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_goblin);
            _searchSettings = ScriptableObject.CreateInstance<PathSearchSettings>();
            _searchSettings.ApplyForTests(MAX_VISITED_NODES, SEARCHES_PER_TICK);
            _pathfinder = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph);
            _mobs = new MobEntityFactory(_world.Contexts, new NetworkIdAllocator(_world.Contexts), _catalog, _settings);

            _systems = CreateSystems(false);
            _systems.Initialize();
            _tick = FIRST_TICK;
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _pathfinder.Dispose();
            _world.Dispose();
            Object.DestroyImmediate(_climb);
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_searchSettings);
        }

        [TestCase(2, 3.5f)]
        [TestCase(6, 0.5f)]
        public void GoblinBehaviour_PursuesTheHiddenPlayerAndClimbsOntoTheWall(int wallHeight, float startX)
        {
            PlaceBlocksInBox(wallHeight);
            _systems.TearDown();
            _systems = CreateSystems(true);
            _systems.Initialize();
            Assert.That(_goblin.Behaviour, Is.Not.Null, "Saved GoblinArcher graph is active");
            GameEntity goblin = _mobs.Create(_goblin, new MobSpawn(new float3(startX, GROUND, TARGET_Z), -math.PI * 0.5f));
            GameEntity player = CreatePlayer(new float3(startX - VISIBLE_TARGET_DISTANCE, GROUND, TARGET_Z));
            Assert.That(goblin.hasMobMoveGoal, Is.False, "The real graph must choose the intent");
            RunTicks(1);
            Assert.That(goblin.hasMobSight, Is.True, "Player is initially visible");
            Assert.That(goblin.mobSight.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(goblin.hasMobTarget, Is.True, "Decide records memory, not the test");
            float3 firstKnownPoint = goblin.mobTarget.LastSeenPosition;
            float3 hiddenPoint = new float3(TARGET_X, GROUND + wallHeight, TARGET_Z);
            player.ReplacePosition(hiddenPoint);

            bool sawHiddenTarget = false;
            bool sawClimb = false;
            bool reachedTop = false;

            for (int index = 0; index < WALK_TICKS; index++)
            {
                RunTicks(1);
                AssertFree(goblin);
                bool isHidden = goblin.hasMobSight == false;
                sawHiddenTarget |= isHidden && goblin.hasMobTarget;
                sawClimb |= goblin.hasClimb && goblin.climb.Value.Mode != ClimbMode.None;

                if (isHidden && goblin.hasMobMoveGoal)
                {
                    Assert.That(goblin.mobTarget.LastSeenPosition, Is.EqualTo(hiddenPoint), "Normal sensing updated the visible point after cover");
                    Assert.That(goblin.mobMoveGoal.Point, Is.EqualTo(hiddenPoint), "Do not retreat from a hidden target within 6 m");
                    Assert.That(goblin.position.Value.x, Is.GreaterThanOrEqualTo(startX - TOLERANCE), "Stay at the wall until grabbing it");
                }

                reachedTop = goblin.position.Value.y >= GROUND + wallHeight - TOLERANCE && goblin.hasClimb == false;

                if (reachedTop)
                    break;
            }

            Assert.That(firstKnownPoint, Is.Not.EqualTo(hiddenPoint));
            Assert.That(sawHiddenTarget, Is.True, "Wall must hide the known player");
            Assert.That(sawClimb, Is.True, "Chase must start a wall grab");
            Assert.That(reachedTop, Is.True, "Goblin must finish mantling onto the wall");
            Assert.That(goblin.position.Value.x, Is.GreaterThan(WALL_X));
            Assert.That(goblin.position.Value.y, Is.EqualTo(GROUND + wallHeight).Within(TOLERANCE));
        }

        [TestCase(2, false)]
        [TestCase(2, true)]
        [TestCase(3, false)]
        [TestCase(6, false)]
        public void Goblin_FollowsAClimbPathOntoTheWall(int wallHeight, bool hasGraph)
        {
            PlaceBlocksInBox(wallHeight);

            if (hasGraph)
                _world.BuildPathGraph();

            GameEntity goblin = CreateGoblin(wallHeight);
            bool hasClimbed = false;
            bool hasMantled = false;

            for (int index = 0; index < WALK_TICKS; index++)
            {
                RunTicks(1);
                AssertFree(goblin);
                hasClimbed |= goblin.hasClimb && goblin.climb.Value.Mode == ClimbMode.Climbing;
                hasMantled |= goblin.hasClimb && goblin.climb.Value.Mode == ClimbMode.Mantling;

                if (goblin.hasClimb)
                    Assert.That(goblin.isCanPerformCombatActions, Is.False, "Hands are busy climbing: bow draw is blocked");
            }

            Assert.That(hasClimbed, Is.True, "Route was completed by climbing");
            Assert.That(hasMantled, Is.True, "Use the shared mantle pose to reach the top");
            Assert.That(goblin.position.Value.y, Is.EqualTo(GROUND + wallHeight).Within(TOLERANCE));
            Assert.That(goblin.isMobArrived, Is.True, "The goblin path must reach the goal");
            Assert.That(goblin.hasClimb, Is.False);
            Assert.That(goblin.isGrounded, Is.True);
            Assert.That(goblin.isCanPerformCombatActions, Is.True);
        }

        [Test]
        public void Goblin_ClimbsEvenInsideItsHorizontalStopDistance()
        {
            const int WALL_HEIGHT = 3;
            const float CLOSE_STOP_DISTANCE = 1.4f;
            PlaceBlocksInBox(WALL_HEIGHT);
            GameEntity goblin = CreateGoblin(WALL_HEIGHT);
            goblin.ReplaceMobMoveGoal(new float3(WALL_X + 0.5f, GROUND + WALL_HEIGHT, 0.5f), FULL_SPEED, CLOSE_STOP_DISTANCE, false);

            RunTicks(WALK_TICKS);

            Assert.That(goblin.position.Value.y, Is.EqualTo(GROUND + WALL_HEIGHT).Within(TOLERANCE), "Slowing near the top waypoint keeps the wall grab");
            Assert.That(goblin.isMobArrived, Is.True);
        }

        [Test]
        public void Goblin_DoesNotClimbAboveItsPathLimit()
        {
            int tooHigh = _goblin.ToPathAgent().ClimbBlocks + 1;
            PlaceBlocksInBox(tooHigh);
            GameEntity goblin = CreateGoblin(tooHigh);

            for (int index = 0; index < WALK_TICKS; index++)
            {
                RunTicks(1);
                Assert.That(goblin.hasClimb, Is.False);
                AssertFree(goblin);
            }

            Assert.That(goblin.position.Value.y, Is.LessThan(GROUND + tooHigh - TOLERANCE));
        }

        [Test]
        public void CeilingAboveTheGoblin_PreventsAClimb()
        {
            const int WALL_HEIGHT = 3;
            PlaceBlocksInBox(WALL_HEIGHT);
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, GROUND + 2, WORLD_MIN), new int3(WORLD_MAX, GROUND + 2, WORLD_MAX), BlockType.Stone);
            GameEntity goblin = CreateGoblin(WALL_HEIGHT);

            for (int index = 0; index < WALK_TICKS; index++)
            {
                RunTicks(1);
                AssertFree(goblin);
                Assert.That(goblin.hasClimb, Is.False);
            }

            Assert.That(goblin.position.Value.y, Is.EqualTo(GROUND).Within(TOLERANCE));
        }

        [Test]
        public void BlockAppearingOnAMantlePath_StopsItWithoutEnteringTheBlock()
        {
            PlaceBlocksInBox(3);
            GameEntity goblin = CreateGoblin(3);
            RunUntilMode(goblin, ClimbMode.Mantling);
            float3 destination = goblin.climb.Value.TransitionTo;
            _world.PlaceBlock((int3)math.floor(destination + math.up()), BlockType.Stone);
            bool hasReleased = false;

            for (int index = 0; index < STAGGER_TICKS; index++)
            {
                RunTicks(1);
                AssertFree(goblin);
                hasReleased |= goblin.hasClimb == false;
            }

            Assert.That(hasReleased, Is.True, "A blocked route stops mantling");
            Assert.That(goblin.position.Value.y, Is.LessThan(destination.y));
        }

        [Test]
        public void StaggerOnTheWall_ReleasesTheGoblinAndReturnsGravity()
        {
            PlaceBlocksInBox(6);
            GameEntity goblin = CreateGoblin(6);
            RunUntilMode(goblin, ClimbMode.Climbing);
            RunTicks(8);
            float heightOnWall = goblin.position.Value.y;
            goblin.ReplaceCombatActionState(_combatActionStateMachine.Staggered(goblin.combatActionState.Value, _tick, STAGGER_TICKS));

            RunTicks(1);

            Assert.That(goblin.hasClimb, Is.False);
            Assert.That(goblin.position.Value.y, Is.LessThan(heightOnWall));
            Assert.That(goblin.velocity.Value.y, Is.LessThan(0f));
            RunTicks(STAGGER_TICKS);
            Assert.That(goblin.position.Value.y, Is.EqualTo(GROUND).Within(TOLERANCE));
        }

        [Test]
        public void ExternalPushOnTheWall_ReleasesItAndMovesTheGoblinAway()
        {
            PlaceBlocksInBox(6);
            GameEntity goblin = CreateGoblin(6);
            RunUntilMode(goblin, ClimbMode.Climbing);
            float xOnWall = goblin.position.Value.x;
            goblin.AddPendingImpulse(new float3(-10f, 0f, 0f));

            RunTicks(1);

            Assert.That(goblin.hasClimb, Is.False);
            Assert.That(goblin.position.Value.x, Is.LessThan(xOnWall));
            AssertFree(goblin);
        }

        [Test]
        public void ClimbState_ReplicatesItsProgressAndRemovalToTheViewer()
        {
            PlaceBlocksInBox(3);
            GameEntity goblin = CreateGoblin(3);
            RunUntilMode(goblin, ClimbMode.Climbing);
            ReplicatedComponentCatalog catalog = _replicatedComponentCatalog;
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(catalog);
            ReplicationWriter packet = new ReplicationWriter();
            GameEntity mirror = new Contexts().game.CreateEntity();
            tracker.Track(goblin);
            tracker.WriteEverything(packet);
            _replicatedChangeApplier.Apply(packet.WrittenBytes, mirror, catalog, _replicatedChangeApplier.NothingSkipped);
            Assert.That(mirror.climb.Value, Is.EqualTo(goblin.climb.Value));
            bool hasMantled = false;

            for (int index = 0; index < WALK_TICKS; index++)
            {
                RunTicks(1);
                packet.Clear();

                if (tracker.TryWriteChanges(packet))
                    _replicatedChangeApplier.Apply(packet.WrittenBytes, mirror, catalog, _replicatedChangeApplier.NothingSkipped);

                Assert.That(mirror.hasClimb, Is.EqualTo(goblin.hasClimb));

                if (goblin.hasClimb)
                {
                    Assert.That(mirror.climb.Value, Is.EqualTo(goblin.climb.Value));
                    hasMantled |= mirror.climb.Value.Mode == ClimbMode.Mantling;
                }
            }

            tracker.Stop();
            Assert.That(hasMantled, Is.True, "Observer receives mantle progress and waypoints");
            Assert.That(mirror.hasClimb, Is.False, "The same replicator delivers wall release");
        }

        [Test]
        public void SameClimb_RepeatsExactlyAtTheSameTicks()
        {
            PlaceBlocksInBox(3);
            GameEntity first = CreateGoblin(3);
            uint networkId = first.networkId.Value;
            List<float3> positions = new List<float3>(WALK_TICKS);
            List<ClimbState> climbs = new List<ClimbState>(WALK_TICKS);

            for (int index = 0; index < WALK_TICKS; index++)
            {
                RunTicks(1);
                positions.Add(first.position.Value);
                climbs.Add(first.hasClimb ? first.climb.Value : default(ClimbState));
            }

            first.Destroy();
            _tick = FIRST_TICK;
            GameEntity second = CreateGoblin(3);
            second.ReplaceNetworkId(networkId);

            for (int index = 0; index < WALK_TICKS; index++)
            {
                RunTicks(1);
                Assert.That(second.position.Value, Is.EqualTo(positions[index]), "Position at tick " + index);
                ClimbState actual = second.hasClimb ? second.climb.Value : default(ClimbState);
                Assert.That(actual, Is.EqualTo(climbs[index]), "Wall grab at tick " + index);
            }
        }

        [Test]
        public void NeighbouringClimbers_KeepClimbingDespitePersonalSeparation()
        {
            PlaceBlocksInBox(3);
            GameEntity left = CreateGoblin(3);
            GameEntity right = CreateGoblin(3);
            right.ReplacePosition(right.position.Value + new float3(0f, 0f, 0.1f));
            bool leftClimbed = false;
            bool rightClimbed = false;

            for (int index = 0; index < WALK_TICKS; index++)
            {
                RunTicks(1);
                AssertFree(left);
                AssertFree(right);
                leftClimbed |= left.hasClimb;
                rightClimbed |= right.hasClimb;
            }

            Assert.That(leftClimbed && rightClimbed, Is.True);
            Assert.That(left.position.Value.y, Is.EqualTo(GROUND + 3).Within(TOLERANCE));
            Assert.That(right.position.Value.y, Is.EqualTo(GROUND + 3).Within(TOLERANCE));
        }

        private Systems CreateSystems(bool withBehaviour)
        {
            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_world.Contexts, _catalog,
                characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                windupTrackingDependency: _testComposition.Get<WindupTracking>()
            );
            Systems systems = new Systems();
            systems.Add(capabilities);
            systems.Add(new ApplyMobClimbSystem(_world.Contexts, _world, _world.MovementSettings,
                    climbTransitionDependency: _testComposition.Get<ClimbTransition>(),
                    ledgeMantleDependency: _testComposition.Get<LedgeMantle>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    wallFinderDependency: _testComposition.Get<WallFinder>()
                ));
            systems.Add(new ApplyMoveDirectionSystem(_world.Contexts, movementStepDependency: _testComposition.Get<MovementStep>()));
            systems.Add(new ApplyJumpSystem(_world.Contexts, movementStepDependency: _testComposition.Get<MovementStep>()));
            systems.Add(new ApplyGravitySystem(_world.Contexts, _world, _world.MovementSettings,
                    flightStepDependency: _testComposition.Get<FlightStep>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    swimStepDependency: _testComposition.Get<SwimStep>(),
                    waterDepthDependency: new WaterDepth()
                ));
            systems.Add(new MoveWithVoxelCollisionSystem(_world.Contexts, _world, _world.MovementSettings,
                movementBodyReaderDependency: _testComposition.Get<MovementBodyReader>(),
                stepUpRulesDependency: _testComposition.Get<StepUpRules>(),
                swimStepDependency: _testComposition.Get<SwimStep>(),
                waterDepthDependency: new WaterDepth()
            ));
            systems.Add(new ResolveCapsuleOverlapsSystem(_world.Contexts, _world, _world.MovementSettings,
                    bodySeparationDependency: _testComposition.Get<BodySeparation>(),
                    movementStepDependency: _testComposition.Get<MovementStep>()
                ));
            systems.Add(new SeparatePersonalSpacesSystem(_world.Contexts, _world, _world.MovementSettings,
                    bodySeparationDependency: _testComposition.Get<BodySeparation>(),
                    movementStepDependency: _testComposition.Get<MovementStep>()
                ));
            systems.Add(new MarkGroundedSystem(_world.Contexts, _world));
            systems.Add(new MarkSwimmingSystem(_world.Contexts, _world, _world.MovementSettings,
                    swimStepDependency: _testComposition.Get<SwimStep>(),
                    waterDepthDependency: new WaterDepth()
                ));
            systems.Add(new DecayPendingImpulsesSystem(_world.Contexts, _world.MovementSettings, movementStepDependency: _testComposition.Get<MovementStep>()));
            systems.Add(new RotateTowardsMoveDirectionSystem(_world.Contexts, _world.MovementSettings, _catalog,
                    mobTurnRulesDependency: _testComposition.Get<MobTurnRules>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    wallFinderDependency: _testComposition.Get<WallFinder>(),
                    grabActionFinderDependency: new GrabActionFinder()
                ));
            systems.Add(capabilities);

            if (withBehaviour)
            {
                MobBrain brain = new MobBrain();
                systems.Add(new NoticeMobAttackersSystem(_world.Contexts,
                        livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                        mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                        teamRelationDependency: _testComposition.Get<TeamRelation>()
                    ));
                systems.Add(new SenseMobTargetsSystem(_world.Contexts, _world, _settings, brain, _catalog,
                        combatInvisibilityDependency: _testComposition.Get<CombatInvisibility>(),
                        livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                        mobAttackerHistoryDependency: _testComposition.Get<MobAttackerHistory>(),
                        mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                        mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                        teamRelationDependency: _testComposition.Get<TeamRelation>(),
                        voxelRaycastDependency: _testComposition.Get<VoxelRaycast>()
                    ));
                systems.Add(new DecideMobBehaviourSystem(_world.Contexts, _settings, brain, new WorldSeed(),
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
                systems.Add(new StartRequestedMobAttacksSystem(_world.Contexts, _settings,
                        livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                        mobAttackStarterDependency: _testComposition.Get<MobAttackStarter>(),
                        packAttackPermissionRulesDependency: _testComposition.Get<PackAttackPermissionRules>(),
                        teamRelationDependency: _testComposition.Get<TeamRelation>()
                    ));
            }

            systems.Add(new FindRequestedPathsSystem(_world.Contexts, _pathfinder, _searchSettings, _settings,
                    flightGoalRulesDependency: _testComposition.Get<FlightGoalRules>()
                ));
            systems.Add(new SteerMobsAlongPathsSystem(_world.Contexts, _world, _settings,
                    flightGoalRulesDependency: _testComposition.Get<FlightGoalRules>(),
                    mobPathMathDependency: _testComposition.Get<MobPathMath>()
                ));

            return systems;
        }

        private GameEntity CreatePlayer(float3 feet)
        {
            GameEntity player = _world.Game.CreateEntity();
            player.AddNetworkId(new NetworkIdAllocator(_world.Contexts).Allocate());
            player.isPlayer = true;
            player.AddPosition(feet);
            player.AddRotation(quaternion.identity);
            player.AddCapsuleShape(PLAYER_RADIUS, PLAYER_HEIGHT);
            player.AddBodyHitbox(new BodyHitbox(PLAYER_RADIUS, PLAYER_HEIGHT));
            player.AddHealth(PLAYER_HEALTH, PLAYER_HEALTH);
            player.AddTeamId(PLAYER_TEAM);

            return player;
        }

        private GameEntity CreateGoblin(int wallHeight)
        {
            GameEntity goblin = _mobs.Create(_goblin, new MobSpawn(new float3(0.5f, GROUND, 0.5f), math.PI * 0.5f));
            Assert.That(goblin.hasPathAgent, Is.True);
            Assert.That(goblin.pathAgent.Value.CanClimb, Is.True, "Goblin must have separate climb settings");
            goblin.AddMobMoveGoal(new float3(7.5f, GROUND + wallHeight, 0.5f), FULL_SPEED, STOP_DISTANCE, false);

            return goblin;
        }

        private void PlaceBlocksInBox(int height)
        {
            _world.PlaceBlocksInBox(new int3(WALL_X, GROUND, -WALL_HALF_WIDTH), new int3(WALL_END_X, GROUND + height - 1, WALL_HALF_WIDTH), BlockType.Stone);
        }

        private void RunTicks(int count)
        {
            for (int index = 0; index < count; index++)
            {
                _tick++;
                _world.Game.ReplaceSimulationTick((int)_tick);
                _systems.Execute();
                _systems.Cleanup();
            }
        }

        private void RunUntilMode(GameEntity goblin, ClimbMode mode)
        {
            for (int index = 0; index < GRAB_TICKS; index++)
            {
                RunTicks(1);

                if (goblin.hasClimb && goblin.climb.Value.Mode == mode)
                    return;
            }

            Assert.Fail("Goblin did not start " + mode + "; feet " + goblin.position.Value);
        }

        private void AssertFree(GameEntity goblin)
        {
            bool isBlocked = default(VoxelBox).IsBlocked(_world, goblin.position.Value, goblin.capsuleShape.Radius, goblin.capsuleShape.Height, out _, out _);
            Assert.That(isBlocked, Is.False, "Body intersects a block at tick " + _tick + ": " + goblin.position.Value);
        }
    }
}
