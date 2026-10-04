using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Navigation
{
    /// <summary>Сглаженный путь идёт по прямой там, где тело проходит, и сохраняет точки перед ступенью.</summary>
    [TestFixture]
    public sealed class PathSmootherTests
    {
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int MAX_VISITED_NODES = 20000;
        private const float LINE_CHECK_STEP = 0.05f;

        private MovementTestWorld _world;
        private VoxelPathfinder _pathfinder;
        private PathSearchResult _result;
        private List<PathWaypoint> _waypoints;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _pathfinder = new VoxelPathfinder();
            _result = new PathSearchResult();
            _waypoints = new List<PathWaypoint>();
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void OpenGround_DiagonalPathBecomesOneStraightLine()
        {
            FindAndSmooth(Feet(0, 0), Feet(12, 5));

            Assert.That(_result.Cells.Count, Is.GreaterThan(2));
            Assert.That(_waypoints.Count, Is.EqualTo(2), "лесенка клеток сводится к одной прямой");
            Assert.That(_waypoints[1].Feet, Is.EqualTo(Feet(12, 5)));
        }

        [Test]
        public void WallInTheWay_EveryStraightPieceIsWalkable()
        {
            _world.PlaceWall(new int3(5, GROUND, -5), new int3(5, GROUND + 2, 5), BlockType.Stone);

            FindAndSmooth(Feet(0, 0), Feet(10, 0));

            Assert.That(_waypoints.Count, Is.LessThan(_result.Cells.Count));
            Assert.That(_waypoints.Count, Is.GreaterThan(2), "через стену прямой нет");

            for (int index = 1; index < _waypoints.Count; index++)
                AssertWalkable(_waypoints[index - 1].Feet, _waypoints[index].Feet);
        }

        [Test]
        public void Ledge_KeepsTheStepUpAndThePointBeforeIt()
        {
            _world.PlaceWall(new int3(5, GROUND, -10), new int3(20, GROUND, 10), BlockType.Stone);

            FindAndSmooth(Feet(0, 3), new float3(12.5f, GROUND + 1, 0.5f));

            int stepUp = _waypoints.FindIndex(waypoint => waypoint.Move == PathMove.StepUp);
            Assert.That(stepUp, Is.GreaterThan(0));
            float3 before = _waypoints[stepUp - 1].Feet;
            float3 after = _waypoints[stepUp].Feet;
            Assert.That(after.y - before.y, Is.EqualTo(1f), "ступень начинается из соседней клетки внизу");
            Assert.That(math.distance(before.xz, after.xz), Is.LessThanOrEqualTo(math.SQRT2 + 0.001f));
        }

        private void FindAndSmooth(float3 start, float3 goal)
        {
            PathAgent wolf = Wolf();
            _pathfinder.Find(_world, PathQuery.Create(wolf, start, goal, MAX_VISITED_NODES), _result);
            PathSmoother.Smooth(_world, wolf, _result, _waypoints);

            Assert.That(_result.ReachesGoal, Is.True);
        }

        private void AssertWalkable(float3 from, float3 to)
        {
            PathAgent wolf = Wolf();
            int checks = (int)math.ceil(math.distance(from, to) / LINE_CHECK_STEP);

            for (int check = 0; check <= checks; check++)
            {
                float3 feet = math.lerp(from, to, (float)check / checks);
                bool isBlocked = VoxelBox.IsBlocked(_world, feet, wolf.Radius, wolf.Height, out _, out _);

                Assert.That(isBlocked, Is.False, "прямая от " + from + " до " + to + " задевает блок в " + feet);
                Assert.That(VoxelBox.IsSupported(_world, feet, wolf.Radius), Is.True, "без опоры в " + feet);
            }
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
