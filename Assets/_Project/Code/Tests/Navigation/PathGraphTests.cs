using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Navigation
{
    [TestFixture]
    public sealed class PathGraphTests
    {
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int WORLD_MIN = -32;
        private const int WORLD_MAX = 63;
        private const int WHOLE_WORLD_NODES = 20000;
        private const int SHORT_SEARCH_NODES = 60;
        private const int SEARCH_ATTEMPTS = 12;

        private MovementTestWorld _world;
        private ParallelPathfinder _pathfinder;
        private PathGraph _emptyGraph;
        private ParallelPathfinder _pathfinderWithoutGraph;
        private PathSearchResult _result;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _emptyGraph = new PathGraph();
            _pathfinder = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph);
            _pathfinderWithoutGraph = new ParallelPathfinder(_world.Store, _world.BlockTables, _emptyGraph);
            _result = new PathSearchResult();
        }

        [TearDown]
        public void TearDown()
        {
            _pathfinder.Dispose();
            _pathfinderWithoutGraph.Dispose();
            _emptyGraph.Dispose();
            _world.Dispose();
        }

        [Test]
        public void FlatWorld_GraphHasRegionsAndFindsARoute()
        {
            _world.BuildPathGraph();

            _pathfinder.Find(Query(Wolf(), Feet(0, 0), Feet(40, 30), WHOLE_WORLD_NODES), _result);

            Assert.That(_world.PathGraph.BuiltChunkCount, Is.EqualTo(9));
            Assert.That(_world.PathGraph.RegionCount, Is.GreaterThan(0));
            Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.Route));
            Assert.That(_result.ReachesGoal, Is.True);
        }

        [Test]
        public void EnclosedGoal_GraphRefusesWithoutWalkingTheWholeArea()
        {
            PlaceEnclosureAround(18, 0);
            _world.BuildPathGraph();
            PathQuery query = Query(Wolf(), Feet(0, 0), Feet(18, 0), WHOLE_WORLD_NODES);

            _pathfinderWithoutGraph.Find(query, _result);
            int visitedWithoutGraph = _result.VisitedNodes;
            _pathfinder.Find(query, _result);
            int visitedWithGraph = _result.VisitedNodes;
            Debug.Log("No route: cells without graph " + visitedWithoutGraph + ", with graph " + visitedWithGraph + ", regions " + _result.VisitedRegions);

            Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.NoRoute));
            Assert.That(_result.ReachesGoal, Is.False);
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.Unreachable));
            Assert.That(visitedWithGraph * 10, Is.LessThan(visitedWithoutGraph), "Graph rejects without searching the surroundings");
            Assert.That(math.distance(Last(), new int3(18, GROUND, 0)), Is.LessThan(8f), "Path leads to the enclosure wall");
        }

        [TestCase(-3, 30.66848f, -9.507768f, -6)]
        [TestCase(3, 32.27254f, 9.282022f, 6)]
        public void NoRoute_RetreatBeyondHighLedge_ReachesItsSafeEdge(int startZ, float goalX, float goalZ, int edgeZ)
        {
            const int LEDGE_HEIGHT = 6;
            const int RETREAT_SEARCH_NODES = 1000;
            int top = GROUND + LEDGE_HEIGHT;
            _world.PlaceBlocksInBox(new int3(32, GROUND, -6), new int3(35, top - 1, 6), BlockType.Stone);
            _world.BuildPathGraph();
            PathAgent goblin = Wolf();
            goblin.Radius = 0.28f;
            goblin.Height = 1.32f;
            goblin.ClimbBlocks = LEDGE_HEIGHT;
            goblin.JumpBlocks = 3;
            float3 start = new float3(33.5f, top, startZ + 0.5f);
            float3 goal = new float3(goalX, top, goalZ);
            PathQuery query = Query(goblin, start, goal, RETREAT_SEARCH_NODES);

            _pathfinderWithoutGraph.Find(query, _result);
            int3 edgeWithoutGraph = Last();
            Assert.That(edgeWithoutGraph, Is.EqualTo(new int3(32, top, edgeZ)), "Detailed search finds a safe platform edge");

            _pathfinder.Find(query, _result);

            Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.NoRoute));
            Assert.That(_result.ReachesGoal, Is.False);
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.Unreachable));
            Assert.That(Last(), Is.EqualTo(edgeWithoutGraph), "Nearest region center cannot replace a safe edge closer to the goal");
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(RETREAT_SEARCH_NODES));

            foreach (int3 cell in _result.Cells)
            {
                Assert.That(cell.y, Is.EqualTo(top), "Retreat cannot allow a forbidden six-block drop");
                Assert.That(PathStepRules.IsStandable(_world, goblin, cell), Is.True);
            }
        }

        [Test]
        public void LongDetour_IsWalkedInShortSearchesOnlyWithTheGraph()
        {
            PlaceWallAcrossTheWorld(gapFromX: 55, gapToX: 56, z: 10);
            _world.BuildPathGraph();
            float3 goal = Feet(0, 20);

            int searchesWithGraph = SearchesUntilGoal(_pathfinder, goal);
            int searchesWithoutGraph = SearchesUntilGoal(_pathfinderWithoutGraph, goal);
            Debug.Log("Search budget " + SHORT_SEARCH_NODES + " cells per search: with graph " + searchesWithGraph + " searches, without graph " + searchesWithoutGraph);

            Assert.That(searchesWithGraph, Is.LessThanOrEqualTo(SEARCH_ATTEMPTS), "Short searches reach the goal with the graph");
            Assert.That(searchesWithoutGraph, Is.GreaterThan(SEARCH_ATTEMPTS), "Without the graph, search gets stuck at the wall");
        }

        [Test]
        public void NarrowGapOnAPieceBorder_GraphLetsOnlyTheNarrowBodyThrough()
        {
            PlaceWallAcrossTheWorld(gapFromX: 5, gapToX: 5, z: PathGraphLimits.PIECE_SIZE);
            _world.BuildPathGraph();

            _pathfinder.Find(Query(Wolf(), Feet(5, 0), Feet(5, 20), WHOLE_WORLD_NODES), _result);
            Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.Route));
            Assert.That(_result.ReachesGoal, Is.True);

            _pathfinder.Find(Query(Wide(), Feet(5, 0), Feet(5, 20), WHOLE_WORLD_NODES), _result);
            Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.Unknown), "A narrow reference graph cannot prove no route for a wide body");
            Assert.That(_result.ReachesGoal, Is.False, "Detailed search proves a three-block body cannot fit a one-block gap");
        }

        [Test]
        public void ClimbingSpecies_GraphKnowsTheClimbAndWalkerGetsNoRoute()
        {
            _world.PlaceBlocksInBox(new int3(5, GROUND, -5), new int3(15, GROUND + 3, 5), BlockType.Stone);
            _world.BuildPathGraph();
            float3 cliffTop = new float3(10.5f, GROUND + 4, 0.5f);
            PathAgent climber = Wolf();
            climber.ClimbBlocks = 4;

            _pathfinder.Find(Query(climber, Feet(0, 0), cliffTop, WHOLE_WORLD_NODES), _result);
            Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.Route));
            Assert.That(_result.ReachesGoal, Is.True);

            _pathfinder.Find(Query(Wolf(), Feet(0, 0), cliffTop, WHOLE_WORLD_NODES), _result);
            Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.NoRoute));
        }

        [Test]
        public void EmptyGraph_AnswersUnknownAndSearchWorksAsBefore()
        {
            _pathfinderWithoutGraph.Find(Query(Wolf(), Feet(0, 0), Feet(10, 6), WHOLE_WORLD_NODES), _result);

            Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.Unknown));
            Assert.That(_result.ReachesGoal, Is.True);
        }

        [Test]
        public void GoalHighInTheAir_PathLeadsToTheGroundUnderIt()
        {
            _world.AddAirLayerAbove();
            _world.BuildPathGraph();
            const int FLIGHT_HEIGHT = 30;
            float3 flyingPlayer = new float3(20.5f, GROUND + FLIGHT_HEIGHT, 10.5f);

            _pathfinder.Find(Query(Wolf(), Feet(0, 0), flyingPlayer, WHOLE_WORLD_NODES), _result);
            Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.Route));
            Assert.That(_result.ReachesGoal, Is.True, "Pet follows a flying target along the ground");
            Assert.That(Last(), Is.EqualTo(new int3(20, GROUND, 10)));

            _pathfinderWithoutGraph.Find(Query(Wolf(), Feet(0, 0), flyingPlayer, WHOLE_WORLD_NODES), _result);
            Assert.That(_result.ReachesGoal, Is.True, "Also without the graph");
            Assert.That(Last(), Is.EqualTo(new int3(20, GROUND, 10)));
        }

        private int SearchesUntilGoal(ParallelPathfinder pathfinder, float3 goal)
        {
            float3 start = Feet(0, 0);

            for (int attempt = 1; attempt <= SEARCH_ATTEMPTS; attempt++)
            {
                pathfinder.Find(Query(Wolf(), start, goal, SHORT_SEARCH_NODES), _result);

                if (_result.ReachesGoal)
                    return attempt;

                int3 last = Last();
                start = new float3(last.x + 0.5f, last.y, last.z + 0.5f);
            }

            return SEARCH_ATTEMPTS + 1;
        }

        private void PlaceEnclosureAround(int x, int z)
        {
            _world.PlaceBlocksInBox(new int3(x - 4, GROUND, z - 4), new int3(x + 4, GROUND + 3, z + 4), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(x - 3, GROUND, z - 3), new int3(x + 3, GROUND + 3, z + 3), BlockType.Air);
        }

        private void PlaceWallAcrossTheWorld(int gapFromX, int gapToX, int z)
        {
            _world.PlaceBlocksInBox(new int3(WORLD_MIN, GROUND, z), new int3(WORLD_MAX, GROUND + 2, z), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(gapFromX, GROUND, z), new int3(gapToX, GROUND + 2, z), BlockType.Air);
        }

        private int3 Last()
        {
            return _result.Cells[_result.Cells.Count - 1];
        }

        private static PathQuery Query(PathAgent agent, float3 start, float3 goal, int maxVisitedNodes)
        {
            return PathQuery.Create(agent, start, goal, maxVisitedNodes);
        }

        private static float3 Feet(int x, int z)
        {
            return new float3(x + 0.5f, GROUND, z + 0.5f);
        }

        private static PathAgent Wolf()
        {
            return new PathAgent
            {
                Radius = 0.45f,
                Height = 1.25f,
                StepBlocks = 1,
                FallBlocks = 3,
                Costs = new PathCosts { StepUp = 0.5f, FallPerBlock = 0.5f, Jump = 2f, ClimbPerBlock = 2f, Water = 6f, WaterEdge = 1f }
            };
        }

        private static PathAgent Wide()
        {
            PathAgent wide = Wolf();
            wide.Radius = 1.4f;
            wide.Height = 2.5f;

            return wide;
        }
    }
}
