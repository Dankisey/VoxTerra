using System.Collections.Generic;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Navigation
{
    [TestFixture]
    public sealed class PathSearchTests
    {
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int SURFACE = MovementTestWorld.FLAT_SURFACE_HEIGHT;
        private const int WORLD_MIN = -32;
        private const int WORLD_MAX = 63;
        private const int WHOLE_WORLD_NODES = 20000;
        private const float WOLF_RADIUS = 0.45f;
        private const float WOLF_HEIGHT = 1.25f;
        private const float WIDE_RADIUS = 1.4f;
        private const float WIDE_HEIGHT = 2.5f;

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
        public void FlatGround_PathReachesTheGoalThroughStandableNeighbours()
        {
            PathAgent wolf = Wolf();

            Find(wolf, Feet(0, 0), Feet(10, 6));

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.None));
            Assert.That(Last(_result.Cells), Is.EqualTo(new int3(10, GROUND, 6)));
            AssertEveryCellStandable(wolf);
            AssertNeighbouringCells();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnreachableGoalBeyondHighLedge_PathEndsAtClosestSupportedCell(bool hasGraph)
        {
            const int LEDGE_HEIGHT = 6;
            const int RETREAT_SEARCH_NODES = 1000;
            int top = GROUND + LEDGE_HEIGHT;
            _world.PlaceBlocksInBox(new int3(32, GROUND, -6), new int3(35, top - 1, 6), BlockType.Stone);

            if (hasGraph)
                _world.BuildPathGraph();

            PathAgent goblin = Wolf();
            goblin.Radius = 0.28f;
            goblin.Height = 1.32f;
            goblin.ClimbBlocks = LEDGE_HEIGHT;
            goblin.JumpBlocks = 3;
            float3 start = new float3(33.5f, top, -2.5f);
            float3 goal = new float3(30.66848f, top, -9.507768f);

            Find(goblin, start, goal, RETREAT_SEARCH_NODES);

            Assert.That(_result.ReachesGoal, Is.False);
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.Unreachable));
            Assert.That(Last(_result.Cells), Is.EqualTo(new int3(32, top, -6)));
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(RETREAT_SEARCH_NODES));
            AssertEveryCellStandable(goblin);
            AssertNeighbouringCells();

            foreach (int3 cell in _result.Cells)
                Assert.That(cell.y, Is.EqualTo(top));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NoRoute_ReferenceRegionHasNarrowPassage_WideBodyEndsOnItsReachableSide(bool hasGraph)
        {
            const int LEDGE_HEIGHT = 6;
            const int WALL_HEIGHT = 3;
            const int RETREAT_SEARCH_NODES = 1000;
            int top = GROUND + LEDGE_HEIGHT;
            _world.PlaceBlocksInBox(new int3(32, GROUND, 0), new int3(39, top - 1, 7), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(35, top, 0), new int3(36, top + WALL_HEIGHT - 1, 7), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(35, top, 3), new int3(36, top + WALL_HEIGHT - 1, 3), BlockType.Air);

            if (hasGraph)
                _world.BuildPathGraph();

            PathAgent wide = Wide();
            float3 start = new float3(33.5f, top, 6.5f);
            float3 goal = new float3(44.8f, top, 3.1f);

            Find(wide, start, goal, RETREAT_SEARCH_NODES);

            Assert.That(_result.ReachesGoal, Is.False);
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.Unreachable));
            Assert.That(Last(_result.Cells), Is.EqualTo(new int3(33, top, 3)), "эталонная область не доказывает, что широкое тело прошло щель");
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(RETREAT_SEARCH_NODES));
            AssertEveryCellStandable(wide);

            if (hasGraph)
                Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.Unknown), "широкому телу граф «пути нет» не доказывает: щель проверил подробный поиск");

            foreach (int3 cell in _result.Cells)
                Assert.That(cell.x, Is.LessThan(35), "частичный путь остаётся по доступную сторону стены");
        }

        [Test]
        public void WallInTheWay_PathGoesAroundItThroughStandableCells()
        {
            _world.PlaceBlocksInBox(new int3(5, GROUND, -5), new int3(5, GROUND + 2, 5), BlockType.Stone);
            PathAgent wolf = Wolf();

            Find(wolf, Feet(0, 0), Feet(10, 0));

            Assert.That(_result.ReachesGoal, Is.True);
            AssertEveryCellStandable(wolf);
            AssertNeighbouringCells();
            Assert.That(_result.Cells, Has.Some.Matches<int3>(cell => math.abs(cell.z) > 5), "путь обходит стену с края");
        }

        [Test]
        public void OneBlockLedge_IsWalkedUpWithoutClimbing()
        {
            _world.PlaceBlocksInBox(new int3(5, GROUND, -10), new int3(20, GROUND, 10), BlockType.Stone);
            PathAgent wolf = Wolf();

            Find(wolf, Feet(0, 0), new float3(10.5f, GROUND + 1, 0.5f));

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Moves, Has.Member(PathMove.StepUp));
            Assert.That(_result.Moves, Has.No.Member(PathMove.Climb));
            AssertEveryCellStandable(wolf);
        }

        [Test]
        public void Cliff_ClimbingSpeciesClimbsIt()
        {
            PlaceCliff();
            PathAgent climber = Wolf();
            climber.ClimbBlocks = 4;

            Find(climber, Feet(0, 0), CliffTop());

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Moves, Has.Member(PathMove.Climb));
            AssertEveryCellStandable(climber);
        }

        [Test]
        public void Cliff_NonClimberIsLedToItsFootInstead()
        {
            PlaceCliff();
            PathAgent wolf = Wolf();

            Find(wolf, Feet(0, 0), CliffTop(), WHOLE_WORLD_NODES);

            Assert.That(_result.ReachesGoal, Is.False);
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.Unreachable));
            int3 last = Last(_result.Cells);
            Assert.That(last.y, Is.EqualTo(GROUND));
            Assert.That(last.x, Is.InRange(4, 16), "конец пути у подножия скалы");
            Assert.That(last.z, Is.InRange(-6, 6), "конец пути у подножия скалы");
        }

        [Test]
        public void WideAgent_DoesNotPassAGapOneBlockWide()
        {
            PlaceWallAcrossTheWorld(gapFromX: 5, gapToX: 5);

            Find(Wolf(), Feet(5, 0), Feet(5, 20), WHOLE_WORLD_NODES);
            Assert.That(_result.ReachesGoal, Is.True, "проход в блок пропускает узкое тело");

            Find(Wide(), Feet(5, 0), Feet(5, 20), WHOLE_WORLD_NODES);
            Assert.That(_result.ReachesGoal, Is.False, "тело в три блока шириной в проход в блок не проходит");
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.Unreachable));
        }

        [Test]
        public void WideAgent_PassesAGapThreeBlocksWideOnStandableCells()
        {
            PlaceWallAcrossTheWorld(gapFromX: 4, gapToX: 6);
            PathAgent wide = Wide();

            Find(wide, Feet(5, 0), Feet(5, 20), WHOLE_WORLD_NODES);

            Assert.That(_result.ReachesGoal, Is.True);
            AssertEveryCellStandable(wide);
        }

        [Test]
        public void GoalOutOfReach_SearchStopsAtTheNodeLimit()
        {
            const int NODE_LIMIT = 200;
            _world.PlaceBlocksInBox(new int3(14, GROUND, -4), new int3(22, GROUND + 3, 4), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(15, GROUND, -3), new int3(21, GROUND + 3, 3), BlockType.Air);

            Find(Wolf(), Feet(0, 0), Feet(18, 0), NODE_LIMIT);

            Assert.That(_result.ReachesGoal, Is.False);
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.NodeLimit));
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(NODE_LIMIT));
        }

        [Test]
        public void SameQuery_GivesTheSamePath()
        {
            _world.PlaceBlocksInBox(new int3(5, GROUND, -5), new int3(5, GROUND + 2, 5), BlockType.Stone);
            PathAgent wolf = Wolf();

            Find(wolf, Feet(0, 0), Feet(10, 0));
            List<int3> first = new List<int3>(_result.Cells);

            Find(wolf, Feet(-3, 2), Feet(12, -7));
            using (ParallelPathfinder freshPathfinder = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph))
                freshPathfinder.Find(Query(wolf, Feet(0, 0), Feet(10, 0)), _result);

            Assert.That(_result.Cells, Is.EqualTo(first));
        }

        [Test]
        public void RiverWithABridgeNearby_PathTakesTheBridge()
        {
            PlaceRiverAcrossTheWorld(bridgeX: 3);

            Find(Wolf(), Feet(0, 0), Feet(0, 18));

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Cells, Has.None.Matches<int3>(IsInWater), "сухой мост рядом дешевле брода");
        }

        [Test]
        public void RiverWithTheBridgeFarAway_PathFordsIt()
        {
            PlaceRiverAcrossTheWorld(bridgeX: 50);

            Find(Wolf(), Feet(0, 0), Feet(0, 18));

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Cells, Has.Some.Matches<int3>(IsInWater), "далёкий мост дороже брода");
        }

        [Test]
        public void SpeciesThatNeverEntersWater_GoesToTheFarBridge()
        {
            PlaceRiverAcrossTheWorld(bridgeX: 50);
            PathAgent dryWolf = Wolf();
            dryWolf.Costs.Water = PathCosts.FORBIDDEN;

            Find(dryWolf, Feet(0, 0), Feet(0, 18), WHOLE_WORLD_NODES);

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Cells, Has.None.Matches<int3>(IsInWater));
        }

        [Test]
        public void DeepTrench_JumperJumpsItAndWalkerCannotCross()
        {
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, SURFACE - 4, 8), new int3(WORLD_MAX, SURFACE, 9), BlockType.Air);
            PathAgent jumper = Wolf();
            jumper.JumpBlocks = 3;

            Find(jumper, Feet(0, 0), Feet(0, 18));
            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Moves, Has.Member(PathMove.Jump));
            AssertEveryCellStandable(jumper);

            Find(Wolf(), Feet(0, 0), Feet(0, 18), WHOLE_WORLD_NODES);
            Assert.That(_result.ReachesGoal, Is.False, "без прыжка ров в пять блоков не перейти");
        }

        [Test]
        public void ShallowDrop_IsWalkedOff()
        {
            _world.PlaceBlocksInBox(new int3(5, SURFACE - 1, -10), new int3(20, SURFACE, 10), BlockType.Air);

            Find(Wolf(), Feet(0, 0), new float3(10.5f, GROUND - 2, 0.5f));

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Moves, Has.Member(PathMove.Fall));
        }

        [Test]
        public void StartInTheAir_StartsFromTheGroundBelow()
        {
            Find(Wolf(), new float3(0.5f, GROUND + 1.5f, 0.5f), Feet(4, 0));

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Cells[0], Is.EqualTo(new int3(0, GROUND, 0)));
        }

        private void Find(PathAgent agent, float3 start, float3 goal, int maxVisitedNodes = WHOLE_WORLD_NODES)
        {
            _pathfinder.Find(Query(agent, start, goal, maxVisitedNodes), _result);
        }

        private static PathQuery Query(PathAgent agent, float3 start, float3 goal, int maxVisitedNodes = WHOLE_WORLD_NODES)
        {
            return PathQuery.Create(agent, start, goal, maxVisitedNodes);
        }

        private void PlaceCliff()
        {
            _world.PlaceBlocksInBox(new int3(5, GROUND, -5), new int3(15, GROUND + 3, 5), BlockType.Stone);
        }

        private static float3 CliffTop()
        {
            return new float3(10.5f, GROUND + 4, 0.5f);
        }

        private void PlaceWallAcrossTheWorld(int gapFromX, int gapToX)
        {
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, GROUND, 10), new int3(WORLD_MAX, GROUND + 2, 10), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(gapFromX, GROUND, 10), new int3(gapToX, GROUND + 2, 10), BlockType.Air);
        }

        /// <remarks>Река в блок глубиной течёт вдоль X; мост — два сухих блока поперёк неё.</remarks>
        private void PlaceRiverAcrossTheWorld(int bridgeX)
        {
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, SURFACE, 8), new int3(WORLD_MAX, SURFACE, 10), BlockType.Water);
            _world.PlaceBlocksInBox(new int3(bridgeX, SURFACE, 8), new int3(bridgeX + 1, SURFACE, 10), BlockType.Grass);
        }

        private bool IsInWater(int3 cell)
        {
            return _world.GetBlock(cell) == BlockType.Water;
        }

        private void AssertEveryCellStandable(PathAgent agent)
        {
            foreach (int3 cell in _result.Cells)
                Assert.That(PathStepRules.IsStandable(_world, agent, cell), Is.True, "клетка " + cell);
        }

        private void AssertNeighbouringCells()
        {
            for (int index = 1; index < _result.Cells.Count; index++)
            {
                int3 step = math.abs(_result.Cells[index] - _result.Cells[index - 1]);
                Assert.That(math.cmax(step.xz), Is.EqualTo(1), "клетки " + (index - 1) + " и " + index);
            }
        }

        private static int3 Last(List<int3> cells)
        {
            return cells[cells.Count - 1];
        }

        private static float3 Feet(int x, int z)
        {
            return new float3(x + 0.5f, GROUND, z + 0.5f);
        }

        private static PathAgent Wolf()
        {
            return new PathAgent
            {
                Radius = WOLF_RADIUS,
                Height = WOLF_HEIGHT,
                StepBlocks = 1,
                FallBlocks = 3,
                Costs = DefaultCosts()
            };
        }

        private static PathAgent Wide()
        {
            PathAgent wide = Wolf();
            wide.Radius = WIDE_RADIUS;
            wide.Height = WIDE_HEIGHT;

            return wide;
        }

        private static PathCosts DefaultCosts()
        {
            return new PathCosts
            {
                StepUp = 0.5f,
                FallPerBlock = 0.5f,
                Jump = 2f,
                ClimbPerBlock = 2f,
                Water = 6f,
                WaterEdge = 1f
            };
        }
    }
}
