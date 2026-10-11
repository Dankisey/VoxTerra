using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class CapsuleOverlapTests
    {
        private const int PACK_SIZE = 12;
        private const uint FIRST_NETWORK_ID = 100u;
        private const float RADIUS = 0.45f;
        private const float HEIGHT = 1.25f;
        private const float DISTANCE_TOLERANCE = 0.002f;
        private const float DENSE_SPACING = 0.12f;
        private const float BLOCK_CENTER = 0.5f;
        private const float WALL_FAR_EDGE = 1f;
        private const float NEAR_WALL_X = 1.65f;
        private const int WALL_HEIGHT = 4;

        [TestCase(0f)]
        [TestCase(DENSE_SPACING)]
        public void TwelveCrowdedCapsules_SeparateWithinOneTick(float startSpacing)
        {
            using MovementTestWorld world = new MovementTestWorld();
            GameEntity[] pack = CreatePack(world, startSpacing, false);
            ResolveCapsuleOverlapsSystem overlaps = new ResolveCapsuleOverlapsSystem(world.Contexts, world, world.MovementSettings);

            overlaps.Execute();

            AssertSeparated(pack);

            foreach (GameEntity mob in pack)
                Assert.That(mob.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT));
        }

        [Test]
        public void TwelveCrowdedCapsules_WithTheSameNetworkIds_RepeatBitsAfterReversedCreation()
        {
            using MovementTestWorld forwardWorld = new MovementTestWorld();
            using MovementTestWorld reversedWorld = new MovementTestWorld();
            GameEntity[] forward = CreatePack(forwardWorld, DENSE_SPACING, false);
            GameEntity[] reversed = CreatePack(reversedWorld, DENSE_SPACING, true);
            ResolveCapsuleOverlapsSystem forwardOverlaps = new ResolveCapsuleOverlapsSystem(forwardWorld.Contexts, forwardWorld, forwardWorld.MovementSettings);
            ResolveCapsuleOverlapsSystem reversedOverlaps = new ResolveCapsuleOverlapsSystem(reversedWorld.Contexts, reversedWorld, reversedWorld.MovementSettings);

            forwardOverlaps.Execute();
            reversedOverlaps.Execute();

            for (int index = 0; index < PACK_SIZE; index++)
            {
                uint3 expected = math.asuint(forward[index].position.Value);
                uint3 actual = math.asuint(reversed[index].position.Value);

                Assert.That(math.all(actual == expected), Is.True, "Different position bits for NetworkId " + forward[index].networkId.Value);
            }
        }

        [Test]
        public void CrowdedCapsules_OnDifferentFloors_DoNotPushAcrossHeight()
        {
            using MovementTestWorld world = new MovementTestWorld();
            GameEntity[] lower = CreatePack(world, DENSE_SPACING, false);
            GameEntity above = CreateCapsule(world, FIRST_NETWORK_ID + PACK_SIZE, MovementTestWorld.GroundPosition(0f, 0f) + new float3(0f, HEIGHT, 0f));
            float3 upperStart = above.position.Value;
            ResolveCapsuleOverlapsSystem overlaps = new ResolveCapsuleOverlapsSystem(world.Contexts, world, world.MovementSettings);

            overlaps.Execute();

            AssertSeparated(lower);
            Assert.That(math.all(above.position.Value == upperStart), Is.True);
        }

        [Test]
        public void CapsulePinnedToWall_LeavesRoomForTheOtherWithoutEnteringBlocks()
        {
            using MovementTestWorld world = new MovementTestWorld();
            world.PlaceBlocksInBox(new int3(0, (int)MovementTestWorld.GROUND_HEIGHT, -2), new int3(0, (int)MovementTestWorld.GROUND_HEIGHT + WALL_HEIGHT, 2), BlockType.Stone);
            GameEntity pinned = CreateCapsule(world, FIRST_NETWORK_ID, MovementTestWorld.GroundPosition(WALL_FAR_EDGE + RADIUS, BLOCK_CENTER));
            GameEntity other = CreateCapsule(world, FIRST_NETWORK_ID + 1u, MovementTestWorld.GroundPosition(NEAR_WALL_X, BLOCK_CENTER));
            ResolveCapsuleOverlapsSystem overlaps = new ResolveCapsuleOverlapsSystem(world.Contexts, world, world.MovementSettings);

            overlaps.Execute();

            AssertSeparated(new[] { pinned, other });
            AssertOutsideBlocks(world, pinned);
            AssertOutsideBlocks(world, other);
            Assert.That(pinned.position.Value.x, Is.EqualTo(WALL_FAR_EDGE + RADIUS).Within(DISTANCE_TOLERANCE));
        }

        [Test]
        public void ClosedOneBlockCell_KeepsTrappedCapsulesOutsideBlocks()
        {
            using MovementTestWorld world = new MovementTestWorld();
            int floor = (int)MovementTestWorld.GROUND_HEIGHT;
            world.PlaceBlocksInBox(new int3(-1, floor, -1), new int3(-1, floor + WALL_HEIGHT, 1), BlockType.Stone);
            world.PlaceBlocksInBox(new int3(1, floor, -1), new int3(1, floor + WALL_HEIGHT, 1), BlockType.Stone);
            world.PlaceBlocksInBox(new int3(0, floor, -1), new int3(0, floor + WALL_HEIGHT, -1), BlockType.Stone);
            world.PlaceBlocksInBox(new int3(0, floor, 1), new int3(0, floor + WALL_HEIGHT, 1), BlockType.Stone);
            GameEntity left = CreateCapsule(world, FIRST_NETWORK_ID, MovementTestWorld.GroundPosition(BLOCK_CENTER, BLOCK_CENTER));
            GameEntity right = CreateCapsule(world, FIRST_NETWORK_ID + 1u, MovementTestWorld.GroundPosition(BLOCK_CENTER, BLOCK_CENTER));
            ResolveCapsuleOverlapsSystem overlaps = new ResolveCapsuleOverlapsSystem(world.Contexts, world, world.MovementSettings);

            overlaps.Execute();

            AssertOutsideBlocks(world, left);
            AssertOutsideBlocks(world, right);
        }

        private GameEntity[] CreatePack(MovementTestWorld world, float spacing, bool isReversed)
        {
            GameEntity[] pack = new GameEntity[PACK_SIZE];

            for (int order = 0; order < PACK_SIZE; order++)
            {
                int index = isReversed ? PACK_SIZE - order - 1 : order;
                float3 feet = MovementTestWorld.GroundPosition(index * spacing, 0f);
                pack[index] = CreateCapsule(world, FIRST_NETWORK_ID + (uint)index, feet);
            }

            return pack;
        }

        private GameEntity CreateCapsule(MovementTestWorld world, uint networkId, float3 feet)
        {
            GameEntity entity = world.Game.CreateEntity();
            entity.AddNetworkId(networkId);
            entity.AddPosition(feet);
            entity.AddCapsuleShape(RADIUS, HEIGHT);
            entity.isAlive = true;

            return entity;
        }

        private void AssertSeparated(GameEntity[] capsules)
        {
            for (int left = 0; left < capsules.Length - 1; left++)
            {
                for (int right = left + 1; right < capsules.Length; right++)
                {
                    float distance = math.distance(capsules[left].position.Value.xz, capsules[right].position.Value.xz);
                    float minimum = capsules[left].capsuleShape.Radius + capsules[right].capsuleShape.Radius;

                    Assert.That(distance, Is.GreaterThanOrEqualTo(minimum - DISTANCE_TOLERANCE), "Capsules " + capsules[left].networkId.Value + " and " + capsules[right].networkId.Value);
                }
            }
        }

        private void AssertOutsideBlocks(MovementTestWorld world, GameEntity capsule)
        {
            bool isBlocked = VoxelBox.IsBlocked(world, capsule.position.Value, capsule.capsuleShape.Radius, capsule.capsuleShape.Height, out _, out _);

            Assert.That(isBlocked, Is.False, "Capsule entered a solid block: " + capsule.networkId.Value);
        }
    }
}
