using System.Collections.Generic;
using _Project.Code.Shared.AI;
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
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class MobClimbTests
    {
        private const string GOBLIN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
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
        private const float PLAYER_HEIGHT = 1.9375f;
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

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _climb = ScriptableObject.CreateInstance<ClimbSettings>();
            _world.MovementSettings.ApplyClimbForAuthoring(_climb);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateBaseline());
            _goblin = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(GOBLIN_PATH);
            Assert.That(_goblin, Is.Not.Null, GOBLIN_PATH);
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
            Assert.That(_goblin.Behaviour, Is.Not.Null, "работает сохранённый граф GoblinArcher");
            GameEntity goblin = _mobs.Create(_goblin, MobSpawn.At(new float3(startX, GROUND, TARGET_Z), -math.PI * 0.5f));
            GameEntity player = CreatePlayer(new float3(startX - VISIBLE_TARGET_DISTANCE, GROUND, TARGET_Z));
            Assert.That(goblin.hasMobMoveGoal, Is.False, "намерение должен выбрать настоящий граф");
            RunTicks(1);
            Assert.That(goblin.hasMobSight, Is.True, "сначала игрок действительно виден");
            Assert.That(goblin.mobSight.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(goblin.hasMobTarget, Is.True, "память записывает Decide, а не тест");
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
                    Assert.That(goblin.mobTarget.LastSeenPosition, Is.EqualTo(hiddenPoint), "штатное чутьё обновило видимую точку после укрытия");
                    Assert.That(goblin.mobMoveGoal.Point, Is.EqualTo(hiddenPoint), "от скрытой цели ближе6м не должен отходить");
                    Assert.That(goblin.position.Value.x, Is.GreaterThanOrEqualTo(startX - TOLERANCE), "до хвата не уходит от стены");
                }

                reachedTop = goblin.position.Value.y >= GROUND + wallHeight - TOLERANCE && goblin.hasClimb == false;

                if (reachedTop)
                    break;
            }

            Assert.That(firstKnownPoint, Is.Not.EqualTo(hiddenPoint));
            Assert.That(sawHiddenTarget, Is.True, "стена должна закрыть уже известного игрока");
            Assert.That(sawClimb, Is.True, "погоня должна начать фактический хват");
            Assert.That(reachedTop, Is.True, "гоблин должен завершить подтягивание на верх стены");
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
                    Assert.That(goblin.isCanPerformCombatActions, Is.False, "руки на стене заняты: натяжения быть не может");
            }

            Assert.That(hasClimbed, Is.True, "маршрут действительно исполнен лазанием");
            Assert.That(hasMantled, Is.True, "выход наверх через общую позу подтягивания");
            Assert.That(goblin.position.Value.y, Is.EqualTo(GROUND + wallHeight).Within(TOLERANCE));
            Assert.That(goblin.isMobArrived, Is.True, "путь, найденный для гоблина, должен довести его до цели");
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

            Assert.That(goblin.position.Value.y, Is.EqualTo(GROUND + WALL_HEIGHT).Within(TOLERANCE), "торможение у близкой верхней точки не выключает хват");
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

            Assert.That(hasReleased, Is.True, "занятый путь прекращает подтягивание");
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
            goblin.ReplaceCombatActionState(CombatActionStateMachine.Staggered(goblin.combatActionState.Value, _tick, STAGGER_TICKS));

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
            ReplicatedComponentCatalog catalog = ReplicatedComponentCatalog.Game;
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(catalog);
            ReplicationWriter packet = new ReplicationWriter();
            GameEntity mirror = new Contexts().game.CreateEntity();
            tracker.Track(goblin);
            tracker.WriteEverything(packet);
            ReplicatedChangeApplier.Apply(packet.Written, mirror, catalog, ReplicatedChangeApplier.NothingSkipped);
            Assert.That(mirror.climb.Value, Is.EqualTo(goblin.climb.Value));
            bool hasMantled = false;

            for (int index = 0; index < WALK_TICKS; index++)
            {
                RunTicks(1);
                packet.Clear();

                if (tracker.TryWriteChanges(packet))
                    ReplicatedChangeApplier.Apply(packet.Written, mirror, catalog, ReplicatedChangeApplier.NothingSkipped);

                Assert.That(mirror.hasClimb, Is.EqualTo(goblin.hasClimb));

                if (goblin.hasClimb)
                {
                    Assert.That(mirror.climb.Value, Is.EqualTo(goblin.climb.Value));
                    hasMantled |= mirror.climb.Value.Mode == ClimbMode.Mantling;
                }
            }

            tracker.Stop();
            Assert.That(hasMantled, Is.True, "зрителю едут прогресс и точки пути подтягивания");
            Assert.That(mirror.hasClimb, Is.False, "снятие хвата доезжает тем же репликатором");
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
                Assert.That(second.position.Value, Is.EqualTo(positions[index]), "позиция на тике " + index);
                ClimbState actual = second.hasClimb ? second.climb.Value : default(ClimbState);
                Assert.That(actual, Is.EqualTo(climbs[index]), "хват на тике " + index);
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
            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_world.Contexts, _catalog);
            Systems systems = new Systems();
            systems.Add(capabilities);
            systems.Add(new ApplyMobClimbSystem(_world.Contexts, _world, _world.MovementSettings));
            systems.Add(new ApplyMoveDirectionSystem(_world.Contexts));
            systems.Add(new ApplyJumpSystem(_world.Contexts));
            systems.Add(new ApplyGravitySystem(_world.Contexts, _world, _world.MovementSettings));
            systems.Add(new MoveWithVoxelCollisionSystem(_world.Contexts, _world, _world.MovementSettings));
            systems.Add(new ResolveCapsuleOverlapsSystem(_world.Contexts, _world, _world.MovementSettings));
            systems.Add(new SeparatePersonalSpacesSystem(_world.Contexts, _world, _world.MovementSettings));
            systems.Add(new MarkGroundedSystem(_world.Contexts, _world));
            systems.Add(new MarkSwimmingSystem(_world.Contexts, _world, _world.MovementSettings));
            systems.Add(new DecayPendingImpulsesSystem(_world.Contexts, _world.MovementSettings));
            systems.Add(new RotateTowardsMoveDirectionSystem(_world.Contexts, _world.MovementSettings, _catalog));
            systems.Add(capabilities);

            if (withBehaviour)
            {
                MobBrain brain = new MobBrain();
                systems.Add(new NoticeMobAttackersSystem(_world.Contexts));
                systems.Add(new SenseMobTargetsSystem(_world.Contexts, _world, _settings, brain, _catalog));
                systems.Add(new DecideMobBehaviourSystem(_world.Contexts, _settings, brain, new WorldSeed()));
                systems.Add(new StartRequestedMobAttacksSystem(_world.Contexts, _settings));
            }

            systems.Add(new FindRequestedPathsSystem(_world.Contexts, _pathfinder, _searchSettings, _settings));
            systems.Add(new SteerMobsAlongPathsSystem(_world.Contexts, _world, _settings));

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
            player.AddBodyHitbox(BodyHitbox.Standing(PLAYER_RADIUS, PLAYER_HEIGHT));
            player.AddHealth(PLAYER_HEALTH, PLAYER_HEALTH);
            player.AddTeamId(PLAYER_TEAM);

            return player;
        }

        private GameEntity CreateGoblin(int wallHeight)
        {
            GameEntity goblin = _mobs.Create(_goblin, MobSpawn.At(new float3(0.5f, GROUND, 0.5f), math.PI * 0.5f));
            Assert.That(goblin.hasPathAgent, Is.True);
            Assert.That(goblin.pathAgent.Value.CanClimb, Is.True, "у гоблина должны быть отдельные настройки лазания");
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

            Assert.Fail("гоблин не начал " + mode + "; ступни " + goblin.position.Value);
        }

        private void AssertFree(GameEntity goblin)
        {
            bool isBlocked = VoxelBox.IsBlocked(_world, goblin.position.Value, goblin.capsuleShape.Radius, goblin.capsuleShape.Height, out _, out _);
            Assert.That(isBlocked, Is.False, "тело пересекает блок на тике " + _tick + ": " + goblin.position.Value);
        }
    }
}
