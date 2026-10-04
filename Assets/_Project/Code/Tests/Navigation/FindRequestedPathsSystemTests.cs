using _Project.Code.Shared.Gameplay.Features.Navigation.Systems;
using _Project.Code.Shared.Navigation;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Navigation
{
    /// <summary>Сервер ищет не больше заданного числа путей за тик: старшие запросы первыми, при равенстве — по номеру.</summary>
    [TestFixture]
    public sealed class FindRequestedPathsSystemTests
    {
        private const int SEARCHES_PER_TICK = 2;
        private const int MAX_VISITED_NODES = 2000;
        private const int REQUESTERS = 5;
        private const uint REQUEST_TICK = 10u;
        private const int SEARCH_TICK = 12;
        private const uint FIRST_NETWORK_ID = 100u;

        private MovementTestWorld _world;
        private PathSearchSettings _settings;
        private FindRequestedPathsSystem _system;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _settings = ScriptableObject.CreateInstance<PathSearchSettings>();
            _settings.ApplyForAuthoring(MAX_VISITED_NODES, SEARCHES_PER_TICK);
            _system = new FindRequestedPathsSystem(_world.Contexts, _world, _settings);
            _world.Game.SetSimulationTick(SEARCH_TICK);
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
            Object.DestroyImmediate(_settings);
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
            Assert.That(requesters[2].hasPath, Is.False, "остальные ждут следующего тика");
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

        private GameEntity CreateRequester(int lane, uint requestedAtTick)
        {
            float3 start = MovementTestWorld.GroundPosition(0.5f, lane * 2f + 0.5f);
            float3 goal = MovementTestWorld.GroundPosition(8.5f, lane * 2f + 0.5f);
            GameEntity entity = _world.CreateCharacter(start, 5f, 0f, isGrounded: true);
            entity.ReplaceNetworkId(FIRST_NETWORK_ID + (uint)lane);
            entity.AddPathAgent(new PathAgent { Radius = 0.45f, Height = 1.25f, StepBlocks = 1, FallBlocks = 3 });
            entity.AddFindPathSelfRequest(goal, requestedAtTick);

            return entity;
        }
    }
}
