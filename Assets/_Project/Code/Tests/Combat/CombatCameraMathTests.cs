using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Combat
{
    public sealed class CombatCameraMathTests
    {
        private const float TOLERANCE = 0.0001f;

        [Test]
        public void DesiredPose_SameInputProducesTheSameAimRay()
        {
            CombatAimParams aim = CombatAimParams.Default;
            float3 feet = new float3(3f, 10f, -2f);
            float yaw = math.radians(35f);
            float pitch = math.radians(-10f);

            CombatCameraPose clientPose = CombatCameraMath.DesiredPose(feet, yaw, pitch, 91, aim);
            CombatCameraPose serverPose = CombatCameraMath.DesiredPose(feet, yaw, pitch, 91, aim);
            CombatAimRay clientRay = CombatCameraMath.AimRayOf(clientPose);
            CombatAimRay serverRay = CombatCameraMath.AimRayOf(serverPose);

            AssertVector(clientRay.Origin, serverRay.Origin);
            AssertVector(clientRay.Direction, serverRay.Direction);
        }

        [Test]
        public void ZoomDistance_MiddleByteIsTheExactMiddleOfTheRange()
        {
            float distance = CombatCameraMath.ZoomDistance(CombatCameraMath.MIDDLE_ZOOM, 2f, 6f);

            Assert.AreEqual(4f, distance, TOLERANCE);
        }

        [Test]
        public void ZoomByteAfterDistanceDelta_MiddleDistanceKeepsTheMiddleByte()
        {
            CombatAimParams aim = CombatAimParams.Default;
            byte zoom = CombatCameraMath.ZoomByteAfterDistanceDelta(
                CombatCameraMath.MIDDLE_ZOOM,
                0f,
                aim);

            Assert.AreEqual(CombatCameraMath.MIDDLE_ZOOM, zoom);
        }

        [Test]
        public void TickInterpolation_HalfTickUsesTheMiddleOfAdjacentWeights()
        {
            const float currentWeight = 0.5f;
            const float nextTickWeight = 2f / 3f;
            const float tickPercent = 0.5f;

            float weight = CombatCameraTickInterpolation.Interpolate(
                currentWeight,
                nextTickWeight,
                tickPercent);

            Assert.AreEqual(7f / 12f, weight, TOLERANCE);
        }

        [Test]
        public void ResolveCollision_StopsBeforeTheFirstSolidBlock()
        {
            TestWorld world = new TestWorld(new int3(0, 1, -3));
            CombatCameraPose desired = new CombatCameraPose(
                new float3(0.5f, 1.5f, 0.5f),
                new float3(0.5f, 1.5f, -5.5f),
                new float3(0f, 0f, 1f));

            CombatCameraPose resolved = CombatCameraMath.ResolveCollision(world, desired, 0.1f);

            Assert.AreEqual(-1.9f, resolved.Position.z, TOLERANCE);
            Assert.IsFalse(world.IsSolid((int3)math.floor(resolved.Position)));
        }

        [Test]
        public void VoxelRaycast_UsesTheFirstBlockAlongTheRay()
        {
            TestWorld world = new TestWorld(new int3(0, 0, 2), new int3(0, 0, 4));

            bool hit = VoxelRaycast.TryFirstSolid(
                world,
                new float3(0.5f, 0.5f, 0.5f),
                new float3(0f, 0f, 1f),
                10f,
                out float distance);

            Assert.IsTrue(hit);
            Assert.AreEqual(1.5f, distance, TOLERANCE);
        }

        private static void AssertVector(float3 expected, float3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, TOLERANCE);
            Assert.AreEqual(expected.y, actual.y, TOLERANCE);
            Assert.AreEqual(expected.z, actual.z, TOLERANCE);
        }

        private sealed class TestWorld : IWorld
        {
            private readonly int3[] _solidCells;

            public TestWorld(params int3[] solidCells)
            {
                _solidCells = solidCells;
            }

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                for (int i = 0; i < _solidCells.Length; i++)
                {
                    if (math.all(_solidCells[i] == worldPosition))
                        return true;
                }

                return false;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
