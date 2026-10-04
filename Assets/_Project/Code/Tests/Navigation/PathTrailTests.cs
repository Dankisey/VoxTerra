using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Tests.Navigation
{
    /// <summary>Последователь ищет только дорогу до следа вожака и дальше идёт по нему к той же цели.</summary>
    [TestFixture]
    public sealed class PathTrailTests
    {
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int MAX_VISITED_NODES = 20000;

        private MovementTestWorld _world;
        private PathSearchSlot _leader;
        private PathSearchSlot _follower;
        private PathSearchResult _leaderResult;
        private PathSearchResult _followerResult;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _leader = new PathSearchSlot();
            _follower = new PathSearchSlot();
            _leaderResult = new PathSearchResult();
            _followerResult = new PathSearchResult();
            _world.PlaceWall(new int3(8, GROUND, -10), new int3(8, GROUND + 2, 10), BlockType.Stone);
        }

        [TearDown]
        public void TearDown()
        {
            _leader.Dispose();
            _follower.Dispose();
            _world.Dispose();
        }

        [Test]
        public void Follower_JoinsTheLeaderTrailAndReachesTheSameGoal()
        {
            PathAgent wolf = Wolf();
            float3 goal = Feet(16, 0);

            RunLeader(wolf, Feet(0, 0), goal);
            RunFollower(wolf, Feet(-1, 3), goal);

            Assert.That(_followerResult.JoinsTrail, Is.True);
            Assert.That(_followerResult.ReachesGoal, Is.True);
            Assert.That(Last(_followerResult), Is.EqualTo(Last(_leaderResult)));
            Assert.That(_followerResult.VisitedNodes, Is.LessThan(_leaderResult.VisitedNodes), "последователь ищет меньше вожака");
            AssertWalkableChain(wolf, _followerResult);
        }

        [Test]
        public void FollowerStandingOnTheTrail_TakesItAtOnce()
        {
            PathAgent wolf = Wolf();
            float3 goal = Feet(16, 0);
            RunLeader(wolf, Feet(0, 0), goal);
            int3 onTrail = _leaderResult.Cells[2];

            RunFollower(wolf, new float3(onTrail.x + 0.5f, onTrail.y, onTrail.z + 0.5f), goal);

            Assert.That(_followerResult.JoinsTrail, Is.True);
            Assert.That(_followerResult.VisitedNodes, Is.EqualTo(1));
            Assert.That(_followerResult.Cells.Count, Is.EqualTo(_leaderResult.Cells.Count - 2));
        }

        private void RunLeader(PathAgent agent, float3 start, float3 goal)
        {
            _leader.CreateJob(_world.BlockReader, _world.PathGraph.View, _world.PathGraph.BodyClassIndexOf(agent), PathQuery.Create(agent, start, goal, MAX_VISITED_NODES)).Run();
            _leader.CopyTo(_leaderResult);
            _leader.IndexTrail();
            Assert.That(_leaderResult.ReachesGoal, Is.True);
        }

        private void RunFollower(PathAgent agent, float3 start, float3 goal)
        {
            PathQuery query = PathQuery.Create(agent, start, goal, MAX_VISITED_NODES);
            _follower.CreateJobFollowing(_world.BlockReader, _world.PathGraph.View, _world.PathGraph.BodyClassIndexOf(agent), query, _leader).Run();
            _follower.CopyTo(_followerResult);
        }

        private void AssertWalkableChain(PathAgent agent, PathSearchResult result)
        {
            for (int index = 0; index < result.Cells.Count; index++)
            {
                int3 cell = result.Cells[index];
                Assert.That(PathStepRules.IsStandable(_world, agent, cell), Is.True, "клетка " + cell);

                if (index == 0)
                    continue;

                int3 step = math.abs(cell - result.Cells[index - 1]);
                Assert.That(math.cmax(step.xz), Is.EqualTo(1), "клетки " + (index - 1) + " и " + index);
            }
        }

        private static int3 Last(PathSearchResult result)
        {
            return result.Cells[result.Cells.Count - 1];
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
                Costs = new PathCosts { StepUp = 0.5f, FallPerBlock = 0.5f, Water = 6f, WaterEdge = 1f }
            };
        }
    }
}
