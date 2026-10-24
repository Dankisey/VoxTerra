using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Navigation
{
    [TestFixture]
    public sealed class FlightNavigationTests
    {
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const float HOVER = 1.5f;
        private const float RADIUS = 0.35f;
        private const float HEIGHT = 0.75f;
        private const int BUDGET = 2000;
        private const float SAMPLE_STEP = 0.05f;
        private const float TOLERANCE = 0.001f;

        private MovementTestWorld _world;
        private ParallelPathfinder _pathfinder;
        private PathSearchResult _result;
        private readonly FlightNavigationSettingsFactory _flightNavigationSettingsFactory;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public FlightNavigationTests()
        {
            _flightNavigationSettingsFactory = _testComposition.Get<FlightNavigationSettingsFactory>();
        }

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

        [TestCase(HOVER)]
        [TestCase(9f)]
        public void OpenAir_SurfacePathIsOneStraightLeg(float startAboveGround)
        {
            float3 start = new float3(0.5f, GROUND + startAboveGround, 0.5f);
            float3 goal = new float3(30.5f, GROUND, 6.5f);

            _pathfinder.Find(Query(start, goal, false), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Waypoints.Count, Is.EqualTo(2), "Open air needs no intermediate waypoints");
            Assert.That(_result.Waypoints[1].Feet.y, Is.EqualTo(GROUND + HOVER));
            AssertSafePath();
        }

        [Test]
        public void SurfaceHill_StraightLegsStayAtHoverHeightOverEveryHillColumn()
        {
            const int HILL_FROM_X = 4;
            const int HILL_TO_X = 8;
            _world.PlaceBlocksInBox(new int3(HILL_FROM_X, GROUND, -4), new int3(HILL_TO_X, GROUND + 3, 4), BlockType.Stone);
            float3 start = new float3(0.5f, GROUND + HOVER, 0.5f);
            float3 goal = new float3(12.5f, GROUND, 0.5f);

            _pathfinder.Find(Query(start, goal, false), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            AssertSafePath();

            for (int column = HILL_FROM_X; column <= HILL_TO_X; column++)
            {
                float middle = column + 0.5f;
                Assert.That(PathHeightAt(middle), Is.GreaterThanOrEqualTo(GROUND + 4 + HOVER - TOLERANCE), "Above the middle hill column x = " + middle);
            }
        }

        [Test]
        public void SurfaceHill_RisesBeforeTheWallAndKeepsClearance()
        {
            _world.PlaceBlocksInBox(new int3(4, GROUND, -4), new int3(8, GROUND + 3, 4), BlockType.Stone);
            float3 start = new float3(0.5f, GROUND + HOVER, 0.5f);
            float3 goal = new float3(12.5f, GROUND, 0.5f);

            _pathfinder.Find(Query(start, goal, false), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(HighestPoint(), Is.GreaterThanOrEqualTo(GROUND + 4 + HOVER));
            AssertSafePath();
            Assert.That(_result.Waypoints[_result.Waypoints.Count - 1].Feet.y, Is.EqualTo(GROUND + HOVER));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SurfaceLedge_StartAboveItsColumnDoesNotDescendBeforeClimbing(bool hasPillarInTheWay)
        {
            _world.PlaceBlocksInBox(new int3(4, GROUND, -4), new int3(12, GROUND + 2, 4), BlockType.Stone);

            if (hasPillarInTheWay)
                _world.PlaceBlocksInBox(new int3(5, GROUND + 3, 0), new int3(5, GROUND + 14, 0), BlockType.Stone);

            float3 start = new float3(3.5f, GROUND + HOVER + 1.5f, 0.5f);
            float3 goal = new float3(10.5f, GROUND + 3, 0.5f);

            _pathfinder.Find(Query(start, goal, false), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            AssertSafePath();
            bool hasDetour = false;

            foreach (PathWaypoint point in _result.Waypoints)
                hasDetour |= math.abs(point.Feet.z - start.z) > TOLERANCE;

            Assert.That(hasDetour, Is.EqualTo(hasPillarInTheWay), "Pillar requires an A* detour; a straight corridor does not");

            foreach (PathWaypoint point in _result.Waypoints)
            {
                bool isBeforeTheLedge = point.Feet.x < 4f;

                if (isBeforeTheLedge)
                    Assert.That(point.Feet.y, Is.GreaterThanOrEqualTo(start.y - TOLERANCE), "Path descends before rising onto the ledge at " + point.Feet);
            }
        }

        [Test]
        public void SurfaceValley_DescendsOverTheLowerColumn()
        {
            _world.PlaceBlocksInBox(new int3(4, GROUND - 3, -4), new int3(9, GROUND - 1, 4), BlockType.Air);
            float3 start = new float3(0.5f, GROUND + HOVER, 0.5f);
            float3 goal = new float3(8.5f, GROUND - 3, 0.5f);

            _pathfinder.Find(Query(start, goal, false), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Waypoints[_result.Waypoints.Count - 1].Feet.y, Is.EqualTo(GROUND - 3 + HOVER));
            AssertSafePath();
        }

        [Test]
        public void SurfaceWater_IsFlownOverAtTheWaterTop()
        {
            _world.PlaceBlocksInBox(new int3(3, GROUND - 4, -4), new int3(9, GROUND - 1, 4), BlockType.Water);

            _pathfinder.Find(Query(new float3(0.5f, GROUND + HOVER, 0.5f), new float3(12.5f, GROUND, 0.5f), false), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            AssertSafePath();

            foreach (PathWaypoint point in _result.Waypoints)
                Assert.That(point.Feet.y, Is.EqualTo(GROUND + HOVER));
        }

        [Test]
        public void SurfaceRoof_StartAndNeighbourColumnsUseTheAccessibleFloor()
        {
            _world.PlaceBlocksInBox(new int3(-3, GROUND + 3, -4), new int3(16, GROUND + 3, 4), BlockType.Stone);
            float3 start = new float3(0.5f, GROUND + HOVER, 0.5f);
            float3 goal = new float3(12.5f, GROUND, 0.5f);

            _pathfinder.Find(Query(start, goal, false, 1000), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(HighestPoint(), Is.EqualTo(GROUND + HOVER), "Roof must not become an ascent goal from below");
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(1000));
            AssertSafePath();
        }

        [Test]
        public void SurfaceRoof_WithALedgeChangesHeightBelowTheCeiling()
        {
            _world.PlaceBlocksInBox(new int3(-3, GROUND + 5, -4), new int3(16, GROUND + 5, 4), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(4, GROUND, -4), new int3(8, GROUND, 4), BlockType.Stone);
            float3 start = new float3(0.5f, GROUND + HOVER, 0.5f);
            float3 goal = new float3(12.5f, GROUND, 0.5f);

            _pathfinder.Find(Query(start, goal, false, 1000), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(HighestPoint(), Is.EqualTo(GROUND + 1 + HOVER));
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(1000));
            AssertSafePath();
        }

        [Test]
        public void SurfaceRoof_WithAWallFindsASideDetourInsideTheDefaultBudget()
        {
            _world.PlaceBlocksInBox(new int3(-3, GROUND + 5, -6), new int3(18, GROUND + 5, 6), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(4, GROUND, -2), new int3(4, GROUND + 2, 2), BlockType.Stone);
            float3 start = new float3(0.5f, GROUND + HOVER, 0.5f);
            float3 goal = new float3(14.5f, GROUND, 0.5f);

            _pathfinder.Find(Query(start, goal, false, 1000), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Cells, Is.Not.Empty, "Wall under a roof needs surface A*, not ascent through the ceiling");
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(1000));
            Assert.That(HighestPoint(), Is.EqualTo(GROUND + HOVER));
            AssertSafePath();
        }

        [Test]
        public void SurfaceRoof_WithATwoBlockLedgeKeepsTheLastReachableHeight()
        {
            _world.PlaceBlocksInBox(new int3(-3, GROUND + 5, -6), new int3(16, GROUND + 5, 6), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(4, GROUND, -2), new int3(4, GROUND + 2, 2), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(8, GROUND, -4), new int3(10, GROUND + 1, 4), BlockType.Stone);
            float3 start = new float3(0.5f, GROUND + HOVER, 0.5f);
            float3 goal = new float3(9.5f, GROUND + 2, 0.5f);

            _pathfinder.Find(Query(start, goal, false, 1000), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Cells, Is.Not.Empty, "Wall detour must keep a valid ledge before the ceiling");
            Assert.That(HighestPoint(), Is.EqualTo(GROUND + 2 + HOVER));
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(1000));
            AssertSafePath();
        }

        [Test]
        public void SurfaceRoof_WithoutHoverRoomDoesNotInventABuriedSurfaceOrCrossTheRoof()
        {
            _world.PlaceBlocksInBox(new int3(-3, GROUND + 2, -4), new int3(16, GROUND + 2, 4), BlockType.Stone);
            float3 start = new float3(0.5f, GROUND + 0.25f, 0.5f);
            float3 goal = new float3(12.5f, GROUND, 0.5f);

            _pathfinder.Find(Query(start, goal, false, 1000), _result);

            Assert.That(_result.ReachesGoal, Is.False);
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.StartNotStandable));
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(1000));
            AssertSafePath();
        }

        [Test]
        public void LivingGroundTarget_LocalFlightDescendsToItsBodyHeight()
        {
            float3 start = new float3(0.5f, GROUND + 4.5f, 0.5f);
            float3 goal = new float3(4.5f, GROUND, 0.5f);

            _pathfinder.Find(Query(start, goal, true), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            float3 expected = goal + new float3(0f, _flightNavigationSettingsFactory.Create().GoalHeightOffset, 0f);
            Assert.That(_result.Waypoints[_result.Waypoints.Count - 1].Feet, Is.EqualTo(expected));
            AssertSafePath();
        }

        [Test]
        public void LivingGroundTarget_LocalFlightGoesStraightToItsBody()
        {
            float3 start = new float3(0.5f, GROUND + 4.5f, 0.5f);
            float3 goal = new float3(4.5f, GROUND, 2.5f);

            _pathfinder.Find(Query(start, goal, true), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Waypoints.Count, Is.EqualTo(2), "Short flight in open air is one sloped line");
            AssertSafePath();
        }

        [Test]
        public void HighTarget_ClippedAirVolumeContinuesWithTheNextQuery()
        {
            float3 start = new float3(0.5f, GROUND + HOVER, 0.5f);
            float3 goal = start + new float3(0f, 19f, 0f);
            _world.AddAirLayerAbove();

            for (int search = 0; search < 4; search++)
            {
                _pathfinder.Find(Query(start, goal, true), _result);
                AssertSafePath();
                float3 end = _result.Waypoints[_result.Waypoints.Count - 1].Feet;
                Assert.That(end.y, Is.GreaterThan(start.y));
                Assert.That(end.y - start.y, Is.LessThanOrEqualTo(_flightNavigationSettingsFactory.Create().LocalRadius + TOLERANCE));
                start = end;

                if (search < 3)
                {
                    Assert.That(_result.ReachesGoal, Is.False);
                    Assert.That(_result.Failure, Is.EqualTo(PathFailure.NodeLimit));
                }
            }

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(start.y, Is.EqualTo(goal.y + _flightNavigationSettingsFactory.Create().GoalHeightOffset));
        }

        [Test]
        public void LocalAirWall_ChangesHeightOrGoesAroundWithoutCrossingBlocks()
        {
            _world.PlaceBlocksInBox(new int3(2, GROUND, -2), new int3(2, GROUND + 3, 2), BlockType.Stone);
            float3 start = new float3(0.5f, GROUND + HOVER, 0.5f);
            float3 goal = new float3(4.5f, GROUND + 1f, 0.5f);

            _pathfinder.Find(Query(start, goal, true, 1000), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Cells, Is.Not.Empty, "Direct route blocked: use a local volume detour");
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(1000));
            AssertSafePath();
        }

        [Test]
        public void LocalAirWall_OffCenterStartUsesItsActualFeetForTheWholeVolume()
        {
            _world.PlaceBlocksInBox(new int3(2, GROUND, -2), new int3(2, GROUND + 3, 2), BlockType.Stone);
            float3 start = new float3(0.15f, GROUND + HOVER, 0.85f);
            float3 goal = new float3(4.5f, GROUND + 1f, 0.5f);

            _pathfinder.Find(Query(start, goal, true, 1000), _result);

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Waypoints[0].Feet, Is.EqualTo(start));
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(1000));
            AssertSafePath();
        }

        [Test]
        public void LocalOneBlockGap_DoesNotFitAThreeBlockBody()
        {
            _world.PlaceBlocksInBox(new int3(3, GROUND, -8), new int3(3, GROUND + 12, 8), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(3, GROUND, 0), new int3(3, GROUND + 12, 0), BlockType.Air);
            PathQuery query = Query(new float3(0.5f, GROUND + HOVER, 0.5f), new float3(5.5f, GROUND + 1f, 0.5f), true);
            query.Agent.Radius = 1.4f;

            _pathfinder.Find(query, _result);

            Assert.That(_result.ReachesGoal, Is.False);
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(BUDGET));
            AssertSafePath(query.Agent);
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(20)]
        public void SurfaceReadBudget_IsLimitedWithoutAnUnreachableAnswer(int limit)
        {
            PathQuery query = Query(new float3(0.5f, GROUND + 10.5f, 0.5f), new float3(15.5f, GROUND, 0.5f), false, limit);

            _pathfinder.Find(query, _result);

            Assert.That(_result.ReachesGoal, Is.False);
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.NodeLimit));
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(limit));
        }

        [Test]
        public void UnknownColumn_NeverBecomesAFlightSurface()
        {
            float3 start = new float3(55.5f, GROUND + HOVER, 0.5f);
            float3 goal = new float3(65.5f, GROUND, 0.5f);

            _pathfinder.Find(Query(start, goal, false), _result);

            Assert.That(_result.ReachesGoal, Is.False);
            AssertSafePath();
        }

        [Test]
        public void RepeatedFlightSearch_ReturnsTheSamePositionsAndBudget()
        {
            _world.PlaceBlocksInBox(new int3(2, GROUND, -2), new int3(2, GROUND + 3, 2), BlockType.Stone);
            PathQuery query = Query(new float3(0.5f, GROUND + HOVER, 0.5f), new float3(4.5f, GROUND + 1f, 0.5f), true);
            _pathfinder.Find(query, _result);
            PathWaypoint[] first = _result.Waypoints.ToArray();
            int firstBudget = _result.VisitedNodes;

            _pathfinder.Find(query, _result);

            Assert.That(_result.Waypoints.Count, Is.EqualTo(first.Length));
            Assert.That(_result.VisitedNodes, Is.EqualTo(firstBudget));

            for (int index = 0; index < first.Length; index++)
                Assert.That(_result.Waypoints[index].Feet, Is.EqualTo(first[index].Feet));
        }

        private PathQuery Query(float3 start, float3 goal, bool followsTarget, int budget = BUDGET)
        {
            PathAgent agent = new PathAgent { Radius = RADIUS, Height = HEIGHT, StepBlocks = 1, FallBlocks = 3 };

            PathQuery query = new PathQuery(agent, start, goal, budget).WithFlightNavigation(HOVER, _testComposition.Get<FlightNavigationSettingsFactory>().Create(), followsTarget);

            return followsTarget ? query.WithGoalAtEnemy() : query;
        }

        private void AssertSafePath()
        {
            AssertSafePath(new PathAgent { Radius = RADIUS, Height = HEIGHT });
        }

        private void AssertSafePath(PathAgent agent)
        {
            Assert.That(_result.VisitedNodes, Is.LessThanOrEqualTo(BUDGET));

            for (int index = 1; index < _result.Waypoints.Count; index++)
            {
                float3 from = _result.Waypoints[index - 1].Feet;
                float3 to = _result.Waypoints[index].Feet;
                int samples = math.max(1, (int)math.ceil(math.distance(from, to) / SAMPLE_STEP));

                for (int sample = 0; sample <= samples; sample++)
                {
                    float3 feet = math.lerp(from, to, (float)sample / samples);
                    bool isBlocked = default(VoxelBox).IsBlocked(_world, feet, agent.Radius, agent.Height, out _, out _);
                    Assert.That(isBlocked, Is.False, "Box intersects terrain at " + feet);
                    bool hasClearance = default(FlightStepRules).HasRoom(_world, agent, feet, _flightNavigationSettingsFactory.Create().GroundClearance);
                    Assert.That(hasClearance, Is.True, "Ground or water clearance violated at " + feet);
                    Assert.That(feet.y, Is.GreaterThan(GROUND - 4f), "Flight must not descend to the bottom");
                }
            }
        }

        private float PathHeightAt(float x)
        {
            for (int index = 1; index < _result.Waypoints.Count; index++)
            {
                float3 from = _result.Waypoints[index - 1].Feet;
                float3 to = _result.Waypoints[index].Feet;
                bool spansX = math.min(from.x, to.x) <= x && x <= math.max(from.x, to.x) && from.x != to.x;

                if (spansX)
                    return math.lerp(from.y, to.y, (x - from.x) / (to.x - from.x));
            }

            return float.NegativeInfinity;
        }

        private float HighestPoint()
        {
            float highest = float.NegativeInfinity;

            foreach (PathWaypoint point in _result.Waypoints)
                highest = math.max(highest, point.Feet.y);

            return highest;
        }
    }
}
