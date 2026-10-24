using _Project.Code.Shared.Gameplay.Features.Navigation.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Navigation;

namespace _Project.Code.Tests.Navigation
{
    [TestFixture]
    public sealed class FindRequestedPathsSystemTests
    {
        private const int SEARCHES_PER_TICK = 2;
        private const int MAX_VISITED_NODES = 2000;
        private const int REQUESTERS = 5;
        private const uint REQUEST_TICK = 10u;
        private const int SEARCH_TICK = 12;
        private const uint FIRST_NETWORK_ID = 100u;
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;

        private MovementTestWorld _world;
        private PathSearchSettings _settings;
        private MobSettings _mobs;
        private ParallelPathfinder _pathfinder;
        private FindRequestedPathsSystem _system;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _settings = ScriptableObject.CreateInstance<PathSearchSettings>();
            _mobs = ScriptableObject.CreateInstance<MobSettings>();
            _settings.ApplyForTests(MAX_VISITED_NODES, SEARCHES_PER_TICK);
            _pathfinder = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph);
            _system = new FindRequestedPathsSystem(_world.Contexts, _pathfinder, _settings, _mobs,
                flightGoalRulesDependency: _testComposition.Get<FlightGoalRules>()
            );
            _world.Game.SetSimulationTick(SEARCH_TICK);
        }

        [TearDown]
        public void TearDown()
        {
            _pathfinder.Dispose();
            _world.Dispose();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_mobs);
        }

        [Test]
        public void ManyRequests_AreServedAFewPerTickByNetworkId()
        {
            GameEntity[] requesters = new GameEntity[REQUESTERS];

            for (int index = REQUESTERS - 1; index >= 0; index--)
                requesters[index] = CreateRequester(index, REQUEST_TICK);

            _system.Execute();

            Assert.That(requesters[0].hasPath, Is.True);
            Assert.That(requesters[1].hasPath, Is.True);
            Assert.That(requesters[2].hasPath, Is.False, "Others wait for the next tick");
            Assert.That(requesters[2].hasFindPathSelfRequest, Is.True);

            _system.Execute();
            _system.Execute();

            foreach (GameEntity requester in requesters)
            {
                Assert.That(requester.hasPath, Is.True);
                Assert.That(requester.hasFindPathSelfRequest, Is.False);
                Assert.That(requester.path.ReachesGoal, Is.True);
                Assert.That(requester.path.FoundAtTick, Is.EqualTo((uint)SEARCH_TICK));
            }
        }

        [Test]
        public void OlderRequest_IsServedBeforeASmallerNetworkId()
        {
            GameEntity younger = CreateRequester(0, REQUEST_TICK);
            GameEntity middle = CreateRequester(1, REQUEST_TICK);
            GameEntity older = CreateRequester(2, REQUEST_TICK - 1u);

            _system.Execute();

            Assert.That(older.hasPath, Is.True);
            Assert.That(younger.hasPath, Is.True);
            Assert.That(middle.hasPath, Is.False);
        }

        [Test]
        public void FoundPath_EndsAtTheGoal()
        {
            GameEntity requester = CreateRequester(0, REQUEST_TICK);

            _system.Execute();

            PathWaypoint[] waypoints = requester.path.Waypoints;
            Assert.That(waypoints.Length, Is.GreaterThanOrEqualTo(2));
            Assert.That(waypoints[waypoints.Length - 1].Feet, Is.EqualTo(requester.path.Goal));
            Assert.That(requester.path.Failure, Is.EqualTo(PathFailure.None));
        }

        [Test]
        public void PackWithOneGoal_EveryMemberGetsAPathToIt()
        {
            _settings.ApplyForTests(MAX_VISITED_NODES, REQUESTERS);
            _world.PlaceBlocksInBox(new int3(6, GROUND, -6), new int3(6, GROUND + 2, 12), BlockType.Stone);
            float3 sharedGoal = new GroundPositionFinder().At(12.5f, 2.5f);
            GameEntity[] pack = new GameEntity[REQUESTERS];

            for (int lane = 0; lane < REQUESTERS; lane++)
            {
                pack[lane] = CreateRequester(lane, REQUEST_TICK);
                pack[lane].ReplaceFindPathSelfRequest(sharedGoal, REQUEST_TICK);
            }

            _system.Execute();

            foreach (GameEntity member in pack)
            {
                PathWaypoint[] waypoints = member.path.Waypoints;
                Assert.That(member.path.ReachesGoal, Is.True);
                Assert.That(waypoints[waypoints.Length - 1].Feet, Is.EqualTo(sharedGoal));
            }
        }

        [Test]
        public void FlyerWithoutSpecies_IsReportedAndNotSearched()
        {
            GameEntity flyer = CreateRequester(0, REQUEST_TICK);
            flyer.AddFlight(GROUND + 1.5f, 3f, 12f);
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("no species"));

            _system.Execute();

            Assert.That(flyer.hasPath, Is.False, "No flight path without hover height");
            Assert.That(flyer.hasFindPathSelfRequest, Is.False);
        }

        private GameEntity CreateRequester(int lane, uint requestedAtTick)
        {
            float3 start = new GroundPositionFinder().At(0.5f, lane * 2f + 0.5f);
            float3 goal = new GroundPositionFinder().At(8.5f, lane * 2f + 0.5f);
            GameEntity entity = _world.CreateCharacter(start, 5f, 0f, isGrounded: true);
            entity.ReplaceNetworkId(FIRST_NETWORK_ID + (uint)lane);
            entity.AddPathAgent(new PathAgent { Radius = 0.45f, Height = 1.25f, StepBlocks = 1, FallBlocks = 3 });
            entity.AddFindPathSelfRequest(goal, requestedAtTick);

            return entity;
        }
    }
}
