using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class GroundSpawnPlacementTests
    {
        private const float WOLF_RADIUS = 0.45f;
        private const float WOLF_HEIGHT = 1.25f;
        private const float HALF_BLOCK = 0.5f;
        private const float QUARTER_BLOCK = 0.25f;
        private const float OFF_GROUND_HEIGHT = 0.1f;
        private const int BLOCK_HEIGHT = 1;
        private const int UNKNOWN_CHUNK_X = 2;
        private const int MAX_ACCEPTED_RAISE = 8;
        private const int TOO_HIGH_RAISE = 9;

        private readonly MovementBody _wolfBody = new MovementBody { Radius = WOLF_RADIUS, Height = WOLF_HEIGHT };
        private readonly float3 _liveFeet = new float3(4.40872f, 73f, 8.90537548f);
        private readonly int3 _liveGroundMin = new int3(3, 72, 8);
        private readonly int3 _liveGroundMax = new int3(4, 72, 9);
        private readonly int3 _liveStepMin = new int3(3, 73, 8);
        private readonly int3 _liveStepMax = new int3(3, 73, 9);

        private MovementTestWorld _world;
        private readonly GroundSpawnPlacement _groundSpawnPlacement;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public GroundSpawnPlacementTests()
        {
            _groundSpawnPlacement = _testComposition.Get<GroundSpawnPlacement>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void FreeGround_KeepsRequestedFeetExactly()
        {
            _world.PlaceBlocksInBox(_liveGroundMin, _liveGroundMax, BlockType.Stone);

            bool wasPlaced = _groundSpawnPlacement.TryAt(_world, _liveFeet, _wolfBody, out float3 safeFeet);

            Assert.That(wasPlaced, Is.True);
            Assert.That(safeFeet, Is.EqualTo(_liveFeet));
            AssertHasRoomAndSupport(safeFeet);
        }

        [Test]
        public void LiveWolfBesideStep_RaisesWholeBodyWithoutChangingHorizontalPosition()
        {
            _world.PlaceBlocksInBox(_liveGroundMin, _liveGroundMax, BlockType.Stone);
            _world.PlaceBlocksInBox(_liveStepMin, _liveStepMax, BlockType.Stone);
            Assert.That(default(VoxelBox).IsBlocked(_world, _liveFeet, WOLF_RADIUS, WOLF_HEIGHT, out _, out _), Is.True);

            bool wasPlaced = _groundSpawnPlacement.TryAt(_world, _liveFeet, _wolfBody, out float3 safeFeet);

            float3 expectedFeet = _liveFeet + new float3(0f, BLOCK_HEIGHT, 0f);
            Assert.That(wasPlaced, Is.True);
            Assert.That(safeFeet, Is.EqualTo(expectedFeet));
            AssertHasRoomAndSupport(safeFeet);
        }

        [Test]
        public void SeparateCeiling_RejectsInsteadOfJumpingAboveItsFreeTop()
        {
            float3 feet = new GroundPositionFinder().At(HALF_BLOCK, HALF_BLOCK);
            int roofY = (int)feet.y + BLOCK_HEIGHT;
            _world.PlaceBlock(new int3(0, roofY, 0), BlockType.Stone);
            float3 aboveRoof = new float3(feet.x, roofY + BLOCK_HEIGHT, feet.z);
            AssertHasRoomAndSupport(aboveRoof);

            bool wasPlaced = _groundSpawnPlacement.TryAt(_world, feet, _wolfBody, out float3 safeFeet);

            Assert.That(wasPlaced, Is.False);
            Assert.That(safeFeet, Is.EqualTo(feet));
        }

        [Test]
        public void StepUnderSeparateCeiling_RejectsTheRaisedBody()
        {
            float3 feet = new GroundPositionFinder().At(HALF_BLOCK, HALF_BLOCK);
            int stepY = (int)feet.y;
            int roofY = stepY + BLOCK_HEIGHT + BLOCK_HEIGHT;
            _world.PlaceBlock(new int3(0, stepY, 0), BlockType.Stone);
            _world.PlaceBlock(new int3(0, roofY, 0), BlockType.Stone);
            float3 aboveRoof = new float3(feet.x, roofY + BLOCK_HEIGHT, feet.z);
            AssertHasRoomAndSupport(aboveRoof);

            bool wasPlaced = _groundSpawnPlacement.TryAt(_world, feet, _wolfBody, out float3 safeFeet);

            Assert.That(wasPlaced, Is.False);
            Assert.That(safeFeet, Is.EqualTo(feet));
        }

        [Test]
        public void UnknownChunkAtShapeEdge_RejectsTheKnownCentre()
        {
            float missingChunkStart = WorldConstants.CHUNK_SIZE * UNKNOWN_CHUNK_X;
            float3 feet = new GroundPositionFinder().At(missingChunkStart - QUARTER_BLOCK, HALF_BLOCK);
            Assert.That(_world.IsResident(new int3(UNKNOWN_CHUNK_X - BLOCK_HEIGHT, 0, 0)), Is.True);
            Assert.That(_world.IsResident(new int3(UNKNOWN_CHUNK_X, 0, 0)), Is.False);

            bool wasPlaced = _groundSpawnPlacement.TryAt(_world, feet, _wolfBody, out float3 safeFeet);

            Assert.That(wasPlaced, Is.False);
            Assert.That(safeFeet, Is.EqualTo(feet));
        }

        [Test]
        public void UnknownChunkAtHead_RejectsTheSupportedFeet()
        {
            int feetY = WorldConstants.CHUNK_SIZE - BLOCK_HEIGHT;
            _world.PlaceBlock(new int3(0, feetY - BLOCK_HEIGHT, 0), BlockType.Stone);
            float3 feet = new float3(HALF_BLOCK, feetY, HALF_BLOCK);
            Assert.That(_world.IsResident(new int3(0, 0, 0)), Is.True);
            Assert.That(_world.IsResident(new int3(0, BLOCK_HEIGHT, 0)), Is.False);
            Assert.That(default(VoxelBox).IsSupported(_world, feet, WOLF_RADIUS), Is.True);

            bool wasPlaced = _groundSpawnPlacement.TryAt(_world, feet, _wolfBody, out float3 safeFeet);

            Assert.That(wasPlaced, Is.False);
            Assert.That(safeFeet, Is.EqualTo(feet));
        }

        [Test]
        public void UnknownSupportChunk_RejectsItsFallbackStoneBelowKnownAir()
        {
            _world.AddAirLayerAbove();
            _world.Store.Release(new int3(0, 0, 0));
            float3 feet = new float3(HALF_BLOCK, WorldConstants.CHUNK_SIZE, HALF_BLOCK);
            Assert.That(_world.IsResident(new int3(0, BLOCK_HEIGHT, 0)), Is.True);
            Assert.That(default(VoxelBox).IsBlocked(_world, feet, WOLF_RADIUS, WOLF_HEIGHT, out _, out _), Is.False);
            Assert.That(default(VoxelBox).IsSupported(_world, feet, WOLF_RADIUS), Is.True);

            bool wasPlaced = _groundSpawnPlacement.TryAt(_world, feet, _wolfBody, out float3 safeFeet);

            Assert.That(wasPlaced, Is.False);
            Assert.That(safeFeet, Is.EqualTo(feet));
        }

        [TestCase(MAX_ACCEPTED_RAISE, true)]
        [TestCase(TOO_HIGH_RAISE, false)]
        public void InitialRaise_IsLimitedToEightMetres(int blocks, bool expectedPlacement)
        {
            float3 feet = new GroundPositionFinder().At(HALF_BLOCK, HALF_BLOCK);
            int firstBlockY = (int)feet.y;
            int lastBlockY = firstBlockY + blocks - BLOCK_HEIGHT;
            _world.PlaceBlocksInBox(new int3(0, firstBlockY, 0), new int3(0, lastBlockY, 0), BlockType.Stone);

            bool wasPlaced = _groundSpawnPlacement.TryAt(_world, feet, _wolfBody, out float3 safeFeet);

            Assert.That(wasPlaced, Is.EqualTo(expectedPlacement));

            if (expectedPlacement)
            {
                float3 expectedFeet = feet + new float3(0f, blocks, 0f);
                Assert.That(safeFeet, Is.EqualTo(expectedFeet));
                AssertHasRoomAndSupport(safeFeet);
            }
            else
            {
                Assert.That(safeFeet, Is.EqualTo(feet));
            }
        }

        [Test]
        public void FreeAirWithoutSupport_RejectsInsteadOfFallingOrMovingSideways()
        {
            float3 feet = new GroundPositionFinder().At(HALF_BLOCK, HALF_BLOCK);
            feet.y += OFF_GROUND_HEIGHT;
            Assert.That(default(VoxelBox).IsBlocked(_world, feet, WOLF_RADIUS, WOLF_HEIGHT, out _, out _), Is.False);
            Assert.That(default(VoxelBox).IsSupported(_world, feet, WOLF_RADIUS), Is.False);

            bool wasPlaced = _groundSpawnPlacement.TryAt(_world, feet, _wolfBody, out float3 safeFeet);

            Assert.That(wasPlaced, Is.False);
            Assert.That(safeFeet, Is.EqualTo(feet));
        }

        private void AssertHasRoomAndSupport(float3 feet)
        {
            Assert.That(default(VoxelBox).IsBlocked(_world, feet, WOLF_RADIUS, WOLF_HEIGHT, out _, out _), Is.False);
            Assert.That(default(VoxelBox).IsSupported(_world, feet, WOLF_RADIUS), Is.True);
        }
    }
}
