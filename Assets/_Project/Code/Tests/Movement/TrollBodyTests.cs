using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Movement
{
    /// <summary>Широкое тяжёлое тело тролля: ступень в два блока, проём в три, брод без плавания.</summary>
    [TestFixture]
    public sealed class TrollBodyTests
    {
        private const string TROLL_PATH = "Assets/_Project/Settings/Mobs/Species/Troll.asset";
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int SURFACE = MovementTestWorld.FLAT_SURFACE_HEIGHT;
        private const int WORLD_MIN = -32;
        private const int WORLD_MAX = 63;
        private const int WHOLE_WORLD_NODES = 20000;
        private const int STEP_X = 3;
        private const int PLATEAU_LENGTH = 14;
        private const int TERRACE_X = 3;
        private const int WALL_Z = 6;
        private const int TERRACE_LENGTH = 6;
        private const int WALK_TICKS = 90;
        private const float TOLERANCE = 0.0001f;
        private static readonly float3 TowardTheStep = new float3(1f, 0f, 0f);

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobSpeciesDefinition _troll;
        private MobSettings _mobSettings;
        private MobEntityFactory _mobs;
        private Systems _systems;
        private ParallelPathfinder _pathfinder;
        private PathSearchResult _result;
        private uint _tick;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateBaseline());
            _troll = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(TROLL_PATH);
            Assert.That(_troll, Is.Not.Null);
            _mobSettings = ScriptableObject.CreateInstance<MobSettings>();
            _mobs = new MobEntityFactory(_world.Contexts, new NetworkIdAllocator(_world.Contexts), _catalog, _mobSettings);
            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_world.Contexts, _catalog);
            _systems = new Systems();
            _systems.Add(capabilities);
            _systems.Add(new AdvanceMobActionsSystem(_world.Contexts, _catalog, _mobSettings));
            _systems.Add(capabilities);
            _systems.Add(new ApplyMoveDirectionSystem(_world.Contexts));
            _systems.Add(new ApplyGravitySystem(_world.Contexts, _world, _world.MovementSettings));
            _systems.Add(new MoveWithVoxelCollisionSystem(_world.Contexts, _world, _world.MovementSettings));
            _systems.Add(new MarkGroundedSystem(_world.Contexts, _world));
            _systems.Initialize();
            _pathfinder = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph);
            _result = new PathSearchResult();
            _tick = 100u;
        }

        [TearDown]
        public void TearDown()
        {
            _pathfinder.Dispose();
            _systems.TearDown();
            _world.Dispose();
            Object.DestroyImmediate(_mobSettings);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void Troll_WalksUpATwoBlockStepWithoutJumping()
        {
            PlaceStep(2);
            GameEntity troll = CreateWalkingTroll();

            RunTicks(WALK_TICKS);

            string state = "ступни " + troll.position.Value + ", скорость " + troll.velocity.Value + ", опора " + troll.isGrounded + ", подъём " + troll.hasSteppingUp;
            Assert.That(troll.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT + 2f).Within(TOLERANCE), state);
            Assert.That(troll.position.Value.x, Is.GreaterThan(STEP_X + 0.5f), state);
        }

        [Test]
        public void Troll_WalksDownATwoBlockStep()
        {
            PlaceStep(2);
            float3 onTheStep = new float3(STEP_X + PLATEAU_LENGTH * 0.5f, SURFACE + 3f, 0.5f);
            GameEntity troll = _mobs.Create(_troll, MobSpawn.At(onTheStep, 0f));
            troll.ReplaceDirection(-TowardTheStep);

            RunTicks(WALK_TICKS * 2);

            string state = "ступни " + troll.position.Value + ", скорость " + troll.velocity.Value + ", опора " + troll.isGrounded + ", подъём " + troll.hasSteppingUp;
            Assert.That(troll.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE), state);
            Assert.That(troll.position.Value.x, Is.LessThan(STEP_X - _troll.Radius), state);
        }

        [Test]
        public void TrollPath_LeadsDownATwoBlockStep()
        {
            PlaceStep(2);

            Find(_troll.ToPathAgent(), Feet(STEP_X + PLATEAU_LENGTH / 2, 0, GROUND + 2), Feet(-8, 0, GROUND));

            Assert.That(_result.ReachesGoal, Is.True, "с уступа вниз");
        }

        [TestCase(1)]
        [TestCase(2)]
        public void Troll_WadesOutOfAPool_UpABankAsHighAsItsStep(int bankHeight)
        {
            PlaceStep(bankHeight);
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, GROUND, -8), new int3(STEP_X - 1, GROUND + bankHeight - 1, 8), BlockType.Water);
            GameEntity troll = CreateWalkingTroll();

            RunTicks(WALK_TICKS);

            string state = "ступни " + troll.position.Value + ", скорость " + troll.velocity.Value + ", опора " + troll.isGrounded + ", подъём " + troll.hasSteppingUp + ", плывёт " + troll.isSwimming;
            Assert.That(troll.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT + bankHeight).Within(TOLERANCE), state);
            Assert.That(troll.position.Value.x, Is.GreaterThan(STEP_X + 0.5f), state);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void TrollPath_LeadsOutOfAPool_UpABankAsHighAsItsStep(int bankHeight)
        {
            PlaceStep(bankHeight);
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, GROUND, -8), new int3(STEP_X - 1, GROUND + bankHeight - 1, 8), BlockType.Water);

            Find(_troll.ToPathAgent(), Feet(-6, 0, GROUND), Feet(STEP_X + 8, 0, GROUND + bankHeight));

            Assert.That(_result.ReachesGoal, Is.True, "из воды на берег " + bankHeight);
        }

        [Test]
        public void Troll_WadesOutOfWater_UpTwoOneBlockTerraces()
        {
            PlaceTerracesIntoWater();
            GameEntity troll = CreateWalkingTroll();

            RunTicks(WALK_TICKS * 2);

            string state = "ступни " + troll.position.Value + ", скорость " + troll.velocity.Value + ", опора " + troll.isGrounded + ", подъём " + troll.hasSteppingUp + ", плывёт " + troll.isSwimming;
            Assert.That(troll.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT + 2f).Within(TOLERANCE), state);
            Assert.That(troll.position.Value.x, Is.GreaterThan(TERRACE_X + TERRACE_LENGTH + 0.5f), state);
        }

        [Test]
        public void TrollPath_LeadsOutOfWater_UpTwoOneBlockTerraces()
        {
            PlaceTerracesIntoWater();

            Find(_troll.ToPathAgent(), Feet(-6, 0, GROUND), Feet(TERRACE_X + TERRACE_LENGTH + 8, 0, GROUND + 2));

            Assert.That(_result.ReachesGoal, Is.True);
        }

        [Test]
        public void TrollPath_LeadsOutOfWater_FromAnyPlaceOnTheTerraces()
        {
            PlaceTerracesIntoWater();
            System.Collections.Generic.List<string> failures = new System.Collections.Generic.List<string>();
            float3 goal = Feet(TERRACE_X + TERRACE_LENGTH + 8, 0, GROUND + 2);

            for (float x = -6f; x <= TERRACE_X + TERRACE_LENGTH + 2f; x += 0.25f)
            {
                float3 feet = new float3(x, GROUND, 0.5f);

                if (x >= TERRACE_X)
                    feet.y = GROUND + 1;

                if (x >= TERRACE_X + TERRACE_LENGTH)
                    feet.y = GROUND + 2;

                Find(_troll.ToPathAgent(), feet, goal);

                if (_result.ReachesGoal == false)
                    failures.Add(x.ToString("F2"));
            }

            Assert.That(failures, Is.Empty, "нет пути со ступней x = " + string.Join(", ", failures));
        }

        /// <remarks>
        /// Граф связности размечен для плавающего эталона: клетка на дне под водой для него — отдельная область без
        /// переходов. Тролль бредёт по дну, и с графом, спрошенным по его ступням, путь из воды не находился вовсе.
        /// </remarks>
        [Test]
        public void TrollPath_WithTheGraph_LeadsOutOfWaterFromTheBottom()
        {
            PlaceTerracesIntoWater();
            _world.BuildPathGraph();

            Find(_troll.ToPathAgent(), Feet(-4, 0, GROUND), Feet(TERRACE_X + TERRACE_LENGTH + 8, 0, GROUND + 2));

            Assert.That(_result.ReachesGoal, Is.True, "с графом: ответ " + _result.GraphAnswer + ", клеток " + _result.VisitedNodes);
        }

        [Test]
        public void Troll_IsStoppedByAThreeBlockWall()
        {
            PlaceStep(3);
            GameEntity troll = CreateWalkingTroll();

            RunTicks(WALK_TICKS);

            float againstTheWall = STEP_X - _troll.Radius;
            Assert.That(troll.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(troll.position.Value.x, Is.EqualTo(againstTheWall).Within(0.01f), "дошёл до стены и встал");
        }

        [Test]
        public void TrollPath_ClimbsATwoBlockLedgeAndPassesAGapThreeBlocksWide()
        {
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, GROUND, 10), new int3(WORLD_MAX, GROUND + 4, 10), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(4, GROUND, 10), new int3(6, GROUND + 4, 10), BlockType.Air);
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, GROUND, 16), new int3(WORLD_MAX, GROUND + 1, 30), BlockType.Stone);
            PathAgent agent = _troll.ToPathAgent();

            Find(agent, Feet(5, 0, GROUND), Feet(5, 22, GROUND + 2));

            Assert.That(_result.ReachesGoal, Is.True);

            foreach (int3 cell in _result.Cells)
                Assert.That(PathStepRules.IsStandable(_world, agent, cell), Is.True, "клетка " + cell);
        }

        [Test]
        public void TrollPath_DoesNotPassAGapTwoBlocksWide()
        {
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, GROUND, 10), new int3(WORLD_MAX, GROUND + 4, 10), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(4, GROUND, 10), new int3(5, GROUND + 4, 10), BlockType.Air);

            Find(_troll.ToPathAgent(), Feet(5, 0, GROUND), Feet(5, 20, GROUND));

            Assert.That(_result.ReachesGoal, Is.False);
        }

        /// <remarks>
        /// Граф размечен для тела в блок шириной: «пути нет» он доказывает только для такого тела. Широкий тролль стоит
        /// на краях, где узкое тело опоры не находит, и ходит там, где граф перехода не видит. Здесь граф нарочно
        /// устарел — стену убрали после постройки, — и честно отвечает «пути нет».
        /// </remarks>
        [Test]
        public void TrollPath_DoesNotTrustTheNarrowGraphsNoRoute_ButANarrowBodyDoes()
        {
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, GROUND, WALL_Z), new int3(WORLD_MAX, GROUND + 5, WALL_Z), BlockType.Stone);
            _world.BuildPathGraph();
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, GROUND, WALL_Z), new int3(WORLD_MAX, GROUND + 5, WALL_Z), BlockType.Air);
            float3 start = Feet(5, 0, GROUND);
            float3 goal = Feet(5, WALL_Z * 2, GROUND);

            Find(PathGraphLimits.BodyOfSize(1, 2), start, goal);

            Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.NoRoute), "граф устарел и не видит пути");
            Assert.That(_result.ReachesGoal, Is.False, "узкому телу граф по-прежнему отвечает сразу");

            Find(_troll.ToPathAgent(), start, goal);

            Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.Unknown), "широкому телу «пути нет» узкого графа не доказательство");
            Assert.That(_result.ReachesGoal, Is.True, "и подробный поиск находит путь");
        }

        [Test]
        public void TrollPath_FordsAShallowRiver_ButNotOneDeeperThanItsBody()
        {
            PlaceRiver(depth: 2);
            Find(_troll.ToPathAgent(), Feet(5, 0, GROUND), Feet(5, 20, GROUND));
            Assert.That(_result.ReachesGoal, Is.True, "брод: вода до пояса");

            PlaceRiver(depth: 4);
            Find(_troll.ToPathAgent(), Feet(5, 0, GROUND), Feet(5, 20, GROUND));
            Assert.That(_result.ReachesGoal, Is.False, "не плавает: вода с головой закрыта");
        }

        private GameEntity CreateWalkingTroll()
        {
            GameEntity troll = _mobs.Create(_troll, MobSpawn.At(MovementTestWorld.GroundPosition(0.5f, 0.5f), 0f));
            troll.ReplaceDirection(TowardTheStep);

            return troll;
        }

        private void PlaceStep(int heightInBlocks)
        {
            int bottom = SURFACE + 1;
            int top = bottom + heightInBlocks - 1;
            _world.PlaceBlocksInBox(new int3(STEP_X, bottom, -4), new int3(STEP_X + PLATEAU_LENGTH, top, 4), BlockType.Stone);
        }

        /// <remarks>Берег в два блока над дном двумя широкими террасами по блоку; вода до верха нижней террасы.</remarks>
        private void PlaceTerracesIntoWater()
        {
            int lower = TERRACE_X;
            int upper = TERRACE_X + TERRACE_LENGTH;
            _world.PlaceBlocksInBox(new int3(lower, GROUND, -12), new int3(WORLD_MAX, GROUND, 12), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(upper, GROUND + 1, -12), new int3(WORLD_MAX, GROUND + 1, 12), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, GROUND, -12), new int3(lower - 1, GROUND + 1, 12), BlockType.Water);
            _world.PlaceBlocksInBox(new int3(lower, GROUND + 1, -12), new int3(upper - 1, GROUND + 1, 12), BlockType.Water);
        }

        /// <remarks>Стоячая вода поперёк пути на заданную глубину над ступнями: дно на уровне земли, сходить и всходить не нужно.</remarks>
        private void PlaceRiver(int depth)
        {
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, GROUND, 8), new int3(WORLD_MAX, GROUND + depth - 1, 12), BlockType.Water);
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

        private void Find(PathAgent agent, float3 start, float3 goal)
        {
            _pathfinder.Find(PathQuery.Create(agent, start, goal, WHOLE_WORLD_NODES), _result);
        }

        private static float3 Feet(int x, int z, int y)
        {
            return new float3(x + 0.5f, y, z + 0.5f);
        }
    }
}
