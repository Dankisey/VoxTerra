using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Navigation
{
    /// <summary>Пловец плывёт по поверхности глубокой воды и выходит на берег; неплавающему вода с головой закрыта.</summary>
    [TestFixture]
    public sealed class SwimPathTests
    {
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int SURFACE = MovementTestWorld.FLAT_SURFACE_HEIGHT;
        private const int WORLD_MIN = -32;
        private const int WORLD_MAX = 63;
        private const int WHOLE_WORLD_NODES = 20000;
        private const int DEEP_WATER_BLOCKS = 4;
        private const float WOLF_RADIUS = 0.45f;
        private const float WOLF_HEIGHT = 1.25f;
        private const int RIVER_NEAR_Z = 8;
        private const int RIVER_FAR_Z = 12;
        private const int FORD_X = 20;

        /// <summary>Клетка поверхности — верхний блок воды: на блок ниже ступней на берегу.</summary>
        private const int SURFACE_CELL_Y = SURFACE;

        private const int LAKE_HALF_SIZE = 10;

        private MovementTestWorld _world;
        private ParallelPathfinder _pathfinder;
        private PathSearchResult _result;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _pathfinder = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph);
            _result = new PathSearchResult();
        }

        [TearDown]
        public void TearDown()
        {
            _pathfinder.Dispose();
            _world.Dispose();
        }

        [Test]
        public void DeepRiver_SwimmerCrossesItAtTheSurface()
        {
            PlaceDeepRiver();

            Find(Wolf(true), Feet(0, 0), Feet(0, 20));

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Cells, Has.Some.Matches<int3>(IsInWater));

            foreach (int3 cell in _result.Cells)
                Assert.That(cell.y, Is.GreaterThanOrEqualTo(SURFACE_CELL_Y), "пловец не ныряет: " + cell);
        }

        [Test]
        public void DeepRiver_NonSwimmerGoesToTheFordInstead()
        {
            PlaceDeepRiver();
            PlaceFord();

            Find(Wolf(false), Feet(0, 0), Feet(0, 20));

            Assert.That(_result.ReachesGoal, Is.True);

            foreach (int3 cell in _result.Cells)
            {
                bool isInRiver = cell.z >= RIVER_NEAR_Z && cell.z <= RIVER_FAR_Z;

                if (isInRiver)
                    Assert.That(cell.x, Is.InRange(FORD_X - 1, FORD_X + 3), "через реку — только бродом: " + cell);
            }
        }

        [Test]
        public void DeepRiverWithoutAFord_NonSwimmerHasNoWay()
        {
            PlaceDeepRiver();

            Find(Wolf(false), Feet(0, 0), Feet(0, 20));

            Assert.That(_result.ReachesGoal, Is.False);
        }

        [Test]
        public void BankAStepAboveTheWater_SwimmerClimbsOutOntoIt()
        {
            PlaceDeepRiver();
            _world.PlaceWall(new int3(WORLD_MIN, GROUND, RIVER_FAR_Z + 1), new int3(WORLD_MAX, GROUND, RIVER_FAR_Z + 12), BlockType.Stone);

            Find(Wolf(true), Feet(0, 0), new float3(0.5f, GROUND + 1, 20.5f));

            Assert.That(_result.ReachesGoal, Is.True, "с поверхности ступень меряется от воды");
        }

        [Test]
        public void Lake_SwimmerCrossesItAndWalkerGoesAround()
        {
            PlaceDeepLake();
            PathAgent swimmer = Wolf(true);
            PathAgent walker = Wolf(false);
            swimmer.Costs.Water = 0f;
            swimmer.Costs.WaterEdge = 0f;

            Find(swimmer, Feet(-LAKE_HALF_SIZE - 2, 0), Feet(LAKE_HALF_SIZE + 2, 0));
            int swimCells = _result.Cells.Count;
            bool hasSwum = _result.Cells.Exists(IsInWater);
            Find(walker, Feet(-LAKE_HALF_SIZE - 2, 0), Feet(LAKE_HALF_SIZE + 2, 0));
            int walkCells = _result.Cells.Count;

            Assert.That(hasSwum, Is.True);
            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(swimCells, Is.LessThan(walkCells), "через озеро короче обхода");
        }

        [Test]
        public void Graph_KnowsTheWayAcrossTheWater()
        {
            PlaceDeepRiver();
            _world.BuildPathGraph();

            Find(Wolf(true), Feet(0, 0), Feet(0, 20));

            Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.Route));
            Assert.That(_result.ReachesGoal, Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SubmergedTarget_SwimmerReachesTheSurfaceAboveIt(bool withGraph)
        {
            PlaceDeepLake();

            if (withGraph)
                _world.BuildPathGraph();

            float3 submergedTarget = new float3(0.5f, SURFACE - DEEP_WATER_BLOCKS + 1, 0.5f);
            Find(Wolf(true), Feet(-LAKE_HALF_SIZE - 2, 0), submergedTarget);

            Assert.That(_result.ReachesGoal, Is.True, "нырнувшая цель не делает поверхность недоступной");
            int3 end = _result.Cells[_result.Cells.Count - 1];
            Assert.That(end, Is.EqualTo(new int3(0, SURFACE_CELL_Y, 0)));

            foreach (int3 cell in _result.Cells)
                Assert.That(cell.y, Is.GreaterThanOrEqualTo(SURFACE_CELL_Y), "пловец не идёт по дну: " + cell);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SubmergedStart_SwimmerFindsTheWayOutFromItsSurface(bool withGraph)
        {
            PlaceDeepLake();

            if (withGraph)
                _world.BuildPathGraph();

            float3 submergedStart = new float3(0.5f, SURFACE - DEEP_WATER_BLOCKS + 1, 0.5f);
            Find(Wolf(true), submergedStart, Feet(LAKE_HALF_SIZE + 2, 0));

            Assert.That(_result.ReachesGoal, Is.True, "пловец сначала всплывает, затем идёт по поверхности");
            Assert.That(_result.Cells[0], Is.EqualTo(new int3(0, SURFACE_CELL_Y, 0)));
        }

        [Test]
        public void DeepSubmergedTarget_UsesTheActualSurfaceAboveTheMovementDepthLimit()
        {
            const int EXTRA_DEPTH = 20;
            int surface = SURFACE + EXTRA_DEPTH;
            _world.PlaceWall(new int3(-LAKE_HALF_SIZE, GROUND, -LAKE_HALF_SIZE),
                new int3(LAKE_HALF_SIZE, surface, LAKE_HALF_SIZE), BlockType.Water);

            Find(Wolf(true), Feet(0, 0), Feet(5, 0));

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Cells[0].y, Is.EqualTo(surface));
            Assert.That(_result.Cells[_result.Cells.Count - 1].y, Is.EqualTo(surface));
        }

        /// <remarks>Глубокая река вдоль X; вода вровень с берегами.</remarks>
        private void PlaceDeepRiver()
        {
            int bottom = SURFACE - DEEP_WATER_BLOCKS + 1;
            _world.PlaceWall(new int3(WORLD_MIN, bottom, RIVER_NEAR_Z), new int3(WORLD_MAX, SURFACE, RIVER_FAR_Z), BlockType.Water);
        }

        /// <summary>Брод: в этих столбцах дно поднято, вода в блок глубиной.</summary>
        private void PlaceFord()
        {
            int bottom = SURFACE - DEEP_WATER_BLOCKS + 1;
            _world.PlaceWall(new int3(FORD_X, bottom, RIVER_NEAR_Z), new int3(FORD_X + 2, SURFACE - 1, RIVER_FAR_Z), BlockType.Stone);
        }

        private void PlaceDeepLake()
        {
            int bottom = SURFACE - DEEP_WATER_BLOCKS + 1;
            _world.PlaceWall(new int3(-LAKE_HALF_SIZE, bottom, -LAKE_HALF_SIZE), new int3(LAKE_HALF_SIZE, SURFACE, LAKE_HALF_SIZE), BlockType.Water);
        }

        private void Find(PathAgent agent, float3 start, float3 goal)
        {
            _pathfinder.Find(PathQuery.Create(agent, start, goal, WHOLE_WORLD_NODES), _result);
        }

        private bool IsInWater(int3 cell)
        {
            return _world.GetBlock(cell) == BlockType.Water;
        }

        private static float3 Feet(int x, int z)
        {
            return new float3(x + 0.5f, GROUND, z + 0.5f);
        }

        private static PathAgent Wolf(bool canSwim)
        {
            return new PathAgent
            {
                Radius = WOLF_RADIUS,
                Height = WOLF_HEIGHT,
                StepBlocks = 1,
                FallBlocks = 3,
                CanSwim = canSwim,
                Costs = new PathCosts
                {
                    StepUp = 0.5f,
                    FallPerBlock = 0.5f,
                    Jump = 2f,
                    ClimbPerBlock = 2f,
                    Water = 6f,
                    WaterEdge = 1f
                }
            };
        }
    }
}
