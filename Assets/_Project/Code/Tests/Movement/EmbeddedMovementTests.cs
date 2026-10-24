using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class EmbeddedMovementTests
    {
        private const float RADIUS = 0.45f;
        private const float HEIGHT = 1.25f;
        private const float GENTLE_SPEED = 0.01f;
        private const float TOLERANCE = 0.00001f;
        private const int AXIS_X = 0;
        private const int AXIS_Z = 2;
        private readonly MovementStep _movementStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public EmbeddedMovementTests()
        {
            _movementStep = _testComposition.Get<MovementStep>();
        }

        [TestCase(AXIS_X, 1f)]
        [TestCase(AXIS_X, -1f)]
        [TestCase(AXIS_Z, 1f)]
        [TestCase(AXIS_Z, -1f)]
        public void BodyAlreadyInLedge_GentleStepDoesNotTeleportAgainstMotion(int axis, float sign)
        {
            using MovementTestWorld world = new MovementTestWorld();
            int ground = (int)MovementTestWorld.GROUND_HEIGHT;
            world.PlaceBlocksInBox(new int3(3, ground, 7), new int3(3, ground + 1, 12), BlockType.Stone);
            float3 start = new float3(3.55f, ground, 9.55f);
            float3 position = start;
            float3 velocity = float3.zero;
            velocity[axis] = GENTLE_SPEED * sign;
            Assert.That(default(VoxelBox).IsBlocked(world, start, RADIUS, HEIGHT, out _, out _), Is.True, "Exact shape of stuck wolf #9");
            _movementStep.MoveThroughVoxels(world, world.MovementSettings, RADIUS, HEIGHT, ref position, ref velocity);

            float signedShift = (position[axis] - start[axis]) * sign;
            float maximumShift = GENTLE_SPEED * SimulationTime.TICK_DELTA + TOLERANCE;
            Assert.That(signedShift, Is.GreaterThanOrEqualTo(-TOLERANCE), "Collision moved the body against the requested step");
            Assert.That(math.distance(start, position), Is.LessThanOrEqualTo(maximumShift), "A small step became a teleport");
        }
    }
}
