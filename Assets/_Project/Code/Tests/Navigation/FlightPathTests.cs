using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Navigation
{
    /// <summary>Воздушный запрос проходит без опоры, но всей формой и только через известный свободный мир.</summary>
    [TestFixture]
    public sealed class FlightPathTests
    {
        private const float AIR_HEIGHT = MovementTestWorld.GROUND_HEIGHT + 10.5f;
        private const float UPPER_AIR_HEIGHT = AIR_HEIGHT + 4f;
        private const int AIR_BLOCK_Y = (int)AIR_HEIGHT;
        private const float BAT_RADIUS = 0.35f;
        private const float BAT_HEIGHT = 0.75f;
        private const float BODY_CENTRE_HEIGHT_SHARE = 0.5f;
        private const int STEP_BLOCKS = 1;
        private const int FALL_BLOCKS = 3;
        private const int MAX_VISITED_NODES = 128;
        private const int DIRECT_WAYPOINT_COUNT = 2;
        private const int AIR_CHECK_BUDGET = 50;
        private const float PARTIAL_DISTANCE = 5f;
        private const float POSITION_TOLERANCE = 0.0001f;
        private const int LAST_BATCH_INDEX = 2;
        private const int HIGH_GROUND_BATCH_INDEX = 1;

        private static readonly float3 _airStart = new float3(0.5f, AIR_HEIGHT, 0.5f);
        private static readonly float3 _upperAirStart = new float3(0.5f, UPPER_AIR_HEIGHT, 0.5f);
        private static readonly float3 _groundStart = new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, 0.5f);
        private static readonly float3 _goalFeet = new float3(8.5f, MovementTestWorld.GROUND_HEIGHT, 0.5f);
        private static readonly float3 _sideStart = new float3(0.5f, AIR_HEIGHT, 0.8f);
        private static readonly float3 _sideGoal = new float3(8.5f, MovementTestWorld.GROUND_HEIGHT, 0.8f);
        private static readonly int3 _sideBlock = new int3(4, AIR_BLOCK_Y, 1);
        private static readonly int3 _ceilingBlock = new int3(4, AIR_BLOCK_Y + 1, 0);
        private static readonly int3 _heightBandBeam = new int3(4, AIR_BLOCK_Y + 2, 0);
        private static readonly float3 _cornerGoal = new float3(6.5f, MovementTestWorld.GROUND_HEIGHT, 6.2f);
        private static readonly int3 _cornerBlock = new int3(3, AIR_BLOCK_Y, 4);
        private static readonly float3 _unknownStart = new float3(55.5f, AIR_HEIGHT, 0.5f);
        private static readonly float3 _unknownGoal = new float3(65.5f, MovementTestWorld.GROUND_HEIGHT, 0.5f);
        private static readonly int3 _unknownChunk = new int3(2, 0, 0);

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
        public void FlightAboveGroundSearchDepth_ReachesGoalAtItsCurrentHeight()
        {
            _pathfinder.Find(CreateQuery(_airStart, _goalFeet).WithFlight(AIR_HEIGHT), _result);

            AssertDirectFlight(_airStart, _goalFeet, AIR_HEIGHT);
        }

        [Test]
        public void GroundQueryAtTheSameHeight_StillNeedsStandableGround()
        {
            _pathfinder.Find(CreateQuery(_airStart, _goalFeet), _result);

            AssertStartNotStandable();
        }

        [Test]
        public void SideWallOutsideTheCentreRay_BlocksTheFlyingBody()
        {
            _world.PlaceBlock(_sideBlock, BlockType.Stone);
            AssertCentreRayClear(_sideStart, _sideGoal);

            _pathfinder.Find(CreateQuery(_sideStart, _sideGoal).WithFlight(AIR_HEIGHT), _result);

            AssertStartNotStandable();
        }

        [Test]
        public void CeilingAboveTheCentreRay_BlocksTheFlyingBody()
        {
            _world.PlaceBlock(_ceilingBlock, BlockType.Stone);
            AssertCentreRayClear(_airStart, _goalFeet);

            _pathfinder.Find(CreateQuery(_airStart, _goalFeet).WithFlight(AIR_HEIGHT), _result);

            AssertStartNotStandable();
        }

        [Test]
        public void DiagonalCornerOutsideTheCentreRay_BlocksTheFlyingBody()
        {
            _world.PlaceBlock(_cornerBlock, BlockType.Stone);
            AssertCentreRayClear(_airStart, _cornerGoal);

            _pathfinder.Find(CreateQuery(_airStart, _cornerGoal).WithFlight(AIR_HEIGHT), _result);

            AssertStartNotStandable();
        }

        [Test]
        public void UnknownChunkOnTheFlightRoute_DoesNotProduceAnAirPath()
        {
            Assert.That(_world.IsResident(_unknownChunk), Is.False);

            _pathfinder.Find(CreateQuery(_unknownStart, _unknownGoal).WithFlight(AIR_HEIGHT), _result);

            AssertStartNotStandable();
        }

        [Test]
        public void BeamBetweenCurrentAndHigherFlightHeight_BlocksTheAirPath()
        {
            _world.PlaceBlock(_heightBandBeam, BlockType.Stone);
            AssertCentreRayClear(_airStart, _goalFeet);
            AssertCentreRayClear(_upperAirStart, _goalFeet);

            _pathfinder.Find(CreateQuery(_airStart, _goalFeet).WithFlight(UPPER_AIR_HEIGHT), _result);

            AssertStartNotStandable();
        }

        [Test]
        public void BeamBetweenCurrentAndLowerFlightHeight_BlocksTheAirPath()
        {
            _world.PlaceBlock(_heightBandBeam, BlockType.Stone);
            AssertCentreRayClear(_upperAirStart, _goalFeet);
            AssertCentreRayClear(_airStart, _goalFeet);

            _pathfinder.Find(CreateQuery(_upperAirStart, _goalFeet).WithFlight(AIR_HEIGHT), _result);

            AssertStartNotStandable();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ClearHeightBand_ReachesGoalWithTwoWaypoints(bool isRising)
        {
            float3 startFeet = isRising ? _airStart : _upperAirStart;
            float flightHeight = isRising ? UPPER_AIR_HEIGHT : AIR_HEIGHT;

            _pathfinder.Find(CreateQuery(startFeet, _goalFeet).WithFlight(flightHeight), _result);

            AssertDirectFlight(startFeet, _goalFeet, flightHeight);
        }

        [Test]
        public void AirCheckBudget_ProducesAPartialPathWithoutGroundFallback()
        {
            PathQuery query = CreateQuery(_airStart, _goalFeet, AIR_CHECK_BUDGET).WithFlight(AIR_HEIGHT);

            _pathfinder.Find(query, _result);

            Assert.That(_result.ReachesGoal, Is.False);
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.NodeLimit));
            Assert.That(_result.Waypoints.Count, Is.EqualTo(DIRECT_WAYPOINT_COUNT));
            Assert.That(_result.Waypoints[0].Feet, Is.EqualTo(_airStart));
            float3 endFeet = _result.Waypoints[DIRECT_WAYPOINT_COUNT - 1].Feet;
            float3 expectedEnd = _airStart + new float3(PARTIAL_DISTANCE, 0f, 0f);

            Assert.That(math.distance(endFeet, expectedEnd), Is.LessThan(POSITION_TOLERANCE));
            Assert.That(_result.VisitedNodes, Is.Zero);
            Assert.That(_result.Cells, Is.Empty);
            Assert.That(_result.Moves, Is.Empty);
            Assert.That(_result.GraphAnswer, Is.EqualTo(PathGraphAnswer.Unknown));
            Assert.That(_result.VisitedRegions, Is.Zero);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void MixedBatch_KeepsFlightAndGroundRulesSeparate(bool isFlightFirst)
        {
            PathQuery flight = CreateQuery(_airStart, _goalFeet).WithFlight(AIR_HEIGHT);
            PathQuery highGround = CreateQuery(_airStart, _goalFeet);
            PathQuery ground = CreateQuery(_groundStart, _goalFeet);
            PathQuery[] queries = isFlightFirst
                ? new[] { flight, highGround, ground }
                : new[] { ground, highGround, flight };
            int flightIndex = isFlightFirst ? 0 : LAST_BATCH_INDEX;
            int groundIndex = isFlightFirst ? LAST_BATCH_INDEX : 0;

            _pathfinder.FindAll(queries);
            _pathfinder.CopyTo(flightIndex, _result);
            AssertDirectFlight(_airStart, _goalFeet, AIR_HEIGHT);

            _pathfinder.CopyTo(HIGH_GROUND_BATCH_INDEX, _result);
            AssertStartNotStandable();

            _pathfinder.CopyTo(groundIndex, _result);
            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.None));
            Assert.That(_result.Cells, Is.Not.Empty);
            Assert.That(_result.Waypoints[_result.Waypoints.Count - 1].Feet, Is.EqualTo(_goalFeet));

            foreach (PathWaypoint waypoint in _result.Waypoints)
                Assert.That(waypoint.Feet.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT));
        }

        private PathQuery CreateQuery(float3 startFeet, float3 goalFeet, int maxVisitedNodes = MAX_VISITED_NODES)
        {
            PathAgent bat = new PathAgent
            {
                Radius = BAT_RADIUS,
                Height = BAT_HEIGHT,
                StepBlocks = STEP_BLOCKS,
                FallBlocks = FALL_BLOCKS
            };

            return PathQuery.Create(bat, startFeet, goalFeet, maxVisitedNodes);
        }

        private void AssertDirectFlight(float3 startFeet, float3 goalFeet, float flightHeight)
        {
            float3 levelGoal = new float3(goalFeet.x, flightHeight, goalFeet.z);

            Assert.That(_result.ReachesGoal, Is.True);
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.None));
            Assert.That(_result.Waypoints.Count, Is.EqualTo(DIRECT_WAYPOINT_COUNT));
            Assert.That(_result.Waypoints[0].Feet, Is.EqualTo(startFeet));
            Assert.That(_result.Waypoints[DIRECT_WAYPOINT_COUNT - 1].Feet, Is.EqualTo(levelGoal));
        }

        private void AssertStartNotStandable()
        {
            Assert.That(_result.ReachesGoal, Is.False);
            Assert.That(_result.Failure, Is.EqualTo(PathFailure.StartNotStandable));
            Assert.That(_result.Waypoints, Is.Empty);
        }

        private void AssertCentreRayClear(float3 startFeet, float3 goalFeet)
        {
            float3 bodyCentre = new float3(0f, BAT_HEIGHT * BODY_CENTRE_HEIGHT_SHARE, 0f);
            float3 from = startFeet + bodyCentre;
            float3 to = new float3(goalFeet.x, startFeet.y, goalFeet.z) + bodyCentre;
            float3 direction = to - from;
            bool isBlocked = VoxelRaycast.TryFirstSolid(_world, from, direction, math.length(direction), out _);

            Assert.That(isBlocked, Is.False, "луч через центр свободен, но край или верх тела задевает блок");
        }
    }
}
