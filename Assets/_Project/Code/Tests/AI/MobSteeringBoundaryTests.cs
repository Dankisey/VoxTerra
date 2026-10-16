using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobSteering.Systems;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobSteeringBoundaryTests
    {
        private const ushort SPECIES_ID = 1;
        private const uint START_TICK = 100u;
        private const uint FOUND_TICK = 90u;
        private const float GROUND = 11f;
        private const float GOAL_DISTANCE = 10f;
        private const float STOP_DISTANCE = 0.5f;
        private const float FLIGHT_HEIGHT = 3f;
        private const float NEXT_WAYPOINT_DISTANCE = 4f;
        private const float DISTANCE_OVER_LIMIT = 0.01f;

        private static readonly float3 _origin = new float3(0.5f, GROUND, 0.5f);
        private static readonly float3 _goal = _origin + new float3(0f, 0f, GOAL_DISTANCE);
        private readonly IWorld _world = new FlatWorld();

        private Contexts _contexts;
        private MobSpeciesDefinition _species;
        private MobSettings _settings;
        private GameEntity _mob;
        private SteerMobsAlongPathsSystem _system;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)START_TICK);
            _species = MobSpeciesDefinition.Create(SPECIES_ID, null);
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_species);
            _mob = _contexts.game.CreateEntity();
            _mob.isMob = true;
            _mob.AddMobSpeciesId(SPECIES_ID);
            _mob.AddPosition(_origin);
            _mob.AddRotation(quaternion.identity);
            _mob.AddDirection(float3.zero);
            _mob.AddMoveSpeed(_species.MoveSpeed);
            _mob.AddMobSteering(0f, 1, FOUND_TICK, START_TICK, _origin, START_TICK);
            _mob.AddPathAgent(default(PathAgent));
            _mob.AddMobMoveGoal(_goal, 1f, STOP_DISTANCE);
            _mob.AddPath(new[] { Waypoint(_origin), Waypoint(_goal) }, _goal, true, PathFailure.None, 2, FOUND_TICK);
            _mob.isGrounded = true;
            _system = new SteerMobsAlongPathsSystem(_contexts, _world, _settings);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_species);
        }

        [Test]
        public void AStaleGoalRequestsItsReplacementOnTheExactRepathTick()
        {
            float3 oldGoal = _goal + new float3(_settings.RepathDistance + DISTANCE_OVER_LIMIT, 0f, 0f);
            _mob.ReplacePath(_mob.path.Waypoints, oldGoal, true, PathFailure.None, 2, FOUND_TICK);
            uint allowedAt = START_TICK + (uint)_settings.RepathTicks;

            ExecuteAt(allowedAt - 1u);
            Assert.That(_mob.hasFindPathSelfRequest, Is.False);
            Assert.That(_mob.mobSteering.LastRequestTick, Is.EqualTo(START_TICK));
            ExecuteAt(allowedAt);

            AssertRequest(_goal, allowedAt);
            Assert.That(_mob.mobSteering.LastRequestTick, Is.EqualTo(allowedAt));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AGoalOnlyBecomesStaleAfterExceedingTheRepathDistance(bool exceedsDistance)
        {
            float distance = _settings.RepathDistance + (exceedsDistance ? DISTANCE_OVER_LIMIT : 0f);
            _mob.ReplacePath(_mob.path.Waypoints, _goal + new float3(distance, 0f, 0f), true, PathFailure.None, 2, FOUND_TICK);

            ExecuteAt(START_TICK + (uint)_settings.RepathTicks);

            Assert.That(_mob.hasFindPathSelfRequest, Is.EqualTo(exceedsDistance));
        }

        [Test]
        public void AStationaryMobRequestsANewPathOnTheExactStuckTick()
        {
            uint stuckAt = START_TICK + (uint)_settings.StuckTicks;

            ExecuteAt(stuckAt - 1u);
            Assert.That(_mob.hasFindPathSelfRequest, Is.False);
            Assert.That(_mob.mobSteering.ProgressTick, Is.EqualTo(START_TICK));
            ExecuteAt(stuckAt);

            AssertRequest(_goal, stuckAt);
            Assert.That(_mob.mobSteering.ProgressTick, Is.EqualTo(stuckAt));
            Assert.That(_mob.mobSteering.ProgressPosition, Is.EqualTo(_origin));
        }

        [Test]
        public void AStuckCheckUpdatesProgressEvenWhenTheRepathWaitHasNotFinished()
        {
            uint stuckAt = START_TICK + (uint)_settings.StuckTicks;
            uint lastRequest = stuckAt - 1u;
            float3 oldProgress = _origin + new float3(_settings.StuckDistance * 0.5f, 0f, 0f);
            _mob.ReplaceMobSteering(0f, 1, FOUND_TICK, lastRequest, oldProgress, START_TICK);

            ExecuteAt(stuckAt);

            Assert.That(_mob.hasFindPathSelfRequest, Is.False);
            Assert.That(_mob.mobSteering.LastRequestTick, Is.EqualTo(lastRequest));
            Assert.That(_mob.mobSteering.ProgressPosition, Is.EqualTo(_origin));
            Assert.That(_mob.mobSteering.ProgressTick, Is.EqualTo(stuckAt));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void APendingRequestOrAMissingPathAgentLeavesTheProgressCheckUntouched(bool hasPendingRequest)
        {
            uint tick = START_TICK + (uint)_settings.StuckTicks;
            float3 oldProgress = _origin + new float3(_settings.StuckDistance * 0.5f, 0f, 0f);
            float3 pendingGoal = _goal + new float3(1f, 0f, 0f);
            _mob.ReplaceMobSteering(0f, 1, FOUND_TICK, START_TICK, oldProgress, START_TICK);

            if (hasPendingRequest)
                _mob.AddFindPathSelfRequest(pendingGoal, FOUND_TICK);
            else
                _mob.RemovePathAgent();

            ExecuteAt(tick);

            Assert.That(_mob.mobSteering.ProgressTick, Is.EqualTo(START_TICK));
            Assert.That(_mob.mobSteering.ProgressPosition, Is.EqualTo(oldProgress));
            Assert.That(_mob.mobSteering.LastRequestTick, Is.EqualTo(START_TICK));
            Assert.That(_mob.hasFindPathSelfRequest, Is.EqualTo(hasPendingRequest));

            if (hasPendingRequest)
                AssertRequest(pendingGoal, FOUND_TICK);
        }

        [Test]
        public void AMissingPathRequestsImmediatelyWithoutWaitingForTheRepathPeriod()
        {
            _mob.RemovePath();

            ExecuteAt(START_TICK);

            AssertRequest(_goal, START_TICK);
            Assert.That(_mob.direction.Value, Is.EqualTo(float3.zero));
            Assert.That(_mob.isMobArrived, Is.False);
        }

        [Test]
        public void ANewFoundTickStartsFollowingTheNewPathInsteadOfKeepingTheOldWaypointIndex()
        {
            const int OLD_WAYPOINT_INDEX = 7;
            uint newFoundTick = START_TICK + 1u;
            PathWaypoint[] newPath =
            {
                Waypoint(_origin),
                Waypoint(_origin + new float3(0f, 0f, NEXT_WAYPOINT_DISTANCE)),
                Waypoint(_goal)
            };
            _mob.ReplaceMobSteering(0f, OLD_WAYPOINT_INDEX, FOUND_TICK, START_TICK, _origin, START_TICK);
            _mob.ReplacePath(newPath, _goal, true, PathFailure.None, newPath.Length, newFoundTick);

            ExecuteAt(newFoundTick);

            Assert.That(_mob.mobSteering.PathFoundAtTick, Is.EqualTo(newFoundTick));
            Assert.That(_mob.mobSteering.WaypointIndex, Is.EqualTo(1));
            Assert.That(_mob.direction.Value.z, Is.GreaterThan(0f));
            Assert.That(_mob.isMobArrived, Is.False);
        }

        [TestCase(PathMove.Jump)]
        [TestCase(PathMove.JumpUp)]
        public void AFlightUsingLegacyGroundWaypointsKeepsItsHeightAndFollowsAJumpLeg(PathMove move)
        {
            float flightHeight = GROUND + FLIGHT_HEIGHT;
            _mob.ReplacePosition(_origin + new float3(0f, FLIGHT_HEIGHT, 0f));
            _mob.AddFlight(flightHeight, _species.VerticalSpeed, _species.VerticalAcceleration);
            _mob.isGrounded = false;
            PathWaypoint[] path =
            {
                Waypoint(_origin),
                new PathWaypoint { Feet = _origin + new float3(0f, 0f, NEXT_WAYPOINT_DISTANCE), Move = move },
                Waypoint(_goal)
            };
            _mob.ReplacePath(path, _goal, true, PathFailure.None, path.Length, FOUND_TICK);

            ExecuteAt(START_TICK);

            Assert.That(_mob.mobSteering.WaypointIndex, Is.EqualTo(1));
            Assert.That(_mob.direction.Value.z, Is.GreaterThan(0f));
            Assert.That(_mob.direction.Value.y, Is.Zero);
            Assert.That(_mob.flight.TargetHeight, Is.EqualTo(flightHeight));
            Assert.That(_mob.isJumpSelfRequest, Is.False, "a flying mob has no ground to jump from");
        }

        [Test]
        public void FollowingAnOrdinaryWalkLegPreservesAnAlreadyPendingJumpRequest()
        {
            _mob.isJumpSelfRequest = true;

            ExecuteAt(START_TICK);

            Assert.That(_mob.isJumpSelfRequest, Is.True);
            Assert.That(_mob.direction.Value.z, Is.GreaterThan(0f));
        }

        private void ExecuteAt(uint tick)
        {
            _contexts.game.ReplaceSimulationTick((int)tick);
            _system.Execute();
        }

        private void AssertRequest(float3 goal, uint tick)
        {
            Assert.That(_mob.hasFindPathSelfRequest, Is.True);
            Assert.That(_mob.findPathSelfRequest.Goal, Is.EqualTo(goal));
            Assert.That(_mob.findPathSelfRequest.RequestedAtTick, Is.EqualTo(tick));
        }

        private static PathWaypoint Waypoint(float3 feet)
        {
            return new PathWaypoint { Feet = feet, Move = PathMove.Walk };
        }

        private sealed class FlatWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return worldPosition.y < GROUND;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
