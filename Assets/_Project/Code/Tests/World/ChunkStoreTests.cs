using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.World
{
    [TestFixture]
    public sealed class ChunkStoreTests
    {
        private const int SLOT_CAPACITY = 8;

        private ChunkStore _store;
        private readonly BlockProperties _blockProperties;
        private readonly ChunkTestFactory _chunkTestFactory;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ChunkStoreTests()
        {
            _blockProperties = _testComposition.Get<BlockProperties>();
            _chunkTestFactory = _testComposition.Get<ChunkTestFactory>();
        }

        [SetUp]
        public void SetUp()
        {
            _store = new ChunkStore(SLOT_CAPACITY);
        }

        [TearDown]
        public void TearDown()
        {
            _store.Dispose();
        }

        [Test]
        public void PackedVoxels_RoundTripEveryPaletteIndexAtEveryPosition()
        {
            NativeArray<byte> packed = new NativeArray<byte>(WorldConstants.PACKED_BYTES_PER_CHUNK, Allocator.Persistent);

            try
            {
                for (int index = 0; index < WorldConstants.CHUNK_VOLUME; index++)
                    default(PackedVoxels).Write(packed, 0, index, (byte)(index % WorldConstants.MAX_PALETTE_SIZE));

                for (int index = 0; index < WorldConstants.CHUNK_VOLUME; index++)
                {
                    byte expected = (byte)(index % WorldConstants.MAX_PALETTE_SIZE);

                    Assert.That(default(PackedVoxels).Read(packed, 0, index), Is.EqualTo(expected), "Index " + index);
                }
            }
            finally
            {
                packed.Dispose();
            }
        }

        [Test]
        public void BlockProperties_SeparateSolidityFromOpacity()
        {
            Assert.That(_blockProperties.IsSolid[(int)BlockType.Stone], Is.True);
            Assert.That(_blockProperties.IsOpaque[(int)BlockType.Stone], Is.True);
            Assert.That(_blockProperties.IsSolid[(int)BlockType.Water], Is.False);
            Assert.That(_blockProperties.IsOpaque[(int)BlockType.Water], Is.False);
            Assert.That(_blockProperties.IsSolid[(int)BlockType.Air], Is.False);
        }

        [Test]
        public void UniformChunk_TakesNoSlot()
        {
            int freeSlotsBefore = _store.FreeSlotCount;
            _chunkTestFactory.StoreUniform(_store, int3.zero, BlockType.Stone);

            Assert.That(_store.FreeSlotCount, Is.EqualTo(freeSlotsBefore));
            Assert.That(_store.IsResident(int3.zero), Is.True);
            Assert.That(_store.GetBlock(new int3(7, 7, 7)), Is.EqualTo(BlockType.Stone));
        }

        [Test]
        public void MixedChunk_TakesSlotAndKeepsEveryBlock()
        {
            int freeSlotsBefore = _store.FreeSlotCount;
            int3 stonePosition = new int3(3, 4, 5);
            int3 sandPosition = new int3(6, 7, 8);
            _chunkTestFactory.StoreWithBlocks(_store, int3.zero, BlockType.Air, new Dictionary<int3, BlockType>
            {
                { stonePosition, BlockType.Stone },
                { sandPosition, BlockType.Sand }
            });

            Assert.That(_store.FreeSlotCount, Is.EqualTo(freeSlotsBefore - 1));
            Assert.That(_store.GetBlock(stonePosition), Is.EqualTo(BlockType.Stone));
            Assert.That(_store.GetBlock(sandPosition), Is.EqualTo(BlockType.Sand));
            Assert.That(_store.GetBlock(new int3(0, 0, 0)), Is.EqualTo(BlockType.Air));
        }

        [Test]
        public void GetBlock_InNonResidentChunk_IsStone()
        {
            Assert.That(_store.IsResident(int3.zero), Is.False);
            Assert.That(_store.GetBlock(new int3(1, 1, 1)), Is.EqualTo(BlockType.Stone));
        }

        [Test]
        public void GetBlock_BelowWorld_IsStoneAndAboveWorld_IsAir()
        {
            Assert.That(_store.GetBlock(new int3(0, -1, 0)), Is.EqualTo(BlockType.Stone));
            Assert.That(_store.GetBlock(new int3(0, WorldConstants.WORLD_HEIGHT_BLOCKS, 0)), Is.EqualTo(BlockType.Air));
        }

        [Test]
        public void Release_ReturnsSlotAndNextChunkReusesIt()
        {
            int3 first = new int3(1, 0, 0);
            int3 second = new int3(2, 0, 0);
            Dictionary<int3, BlockType> mixed = new Dictionary<int3, BlockType>
            {
                {
                    default(ChunkCoordinates).ToWorldOrigin(first), BlockType.Stone }
            };
            _chunkTestFactory.StoreWithBlocks(_store, first, BlockType.Air, mixed);
            int freeSlotsWithOneChunk = _store.FreeSlotCount;

            _store.Release(first);

            Assert.That(_store.FreeSlotCount, Is.EqualTo(freeSlotsWithOneChunk + 1));
            Assert.That(_store.IsResident(first), Is.False);
            _chunkTestFactory.StoreWithBlocks(_store, second, BlockType.Air, new Dictionary<int3, BlockType>
            {
                { default(ChunkCoordinates).ToWorldOrigin(second), BlockType.Stone }
            });

            Assert.That(_store.FreeSlotCount, Is.EqualTo(freeSlotsWithOneChunk));
        }

        [Test]
        public void NegativeWorldPosition_ReadsNegativeChunk()
        {
            int3 negativeChunk = new int3(-1, 0, -1);
            int3 lastBlockOfChunk = new int3(-1, 0, -1);
            _chunkTestFactory.StoreWithBlocks(_store, negativeChunk, BlockType.Air, new Dictionary<int3, BlockType>
            {
                { lastBlockOfChunk, BlockType.Sand }
            });

            Assert.That(default(ChunkCoordinates).ToChunk(lastBlockOfChunk), Is.EqualTo(negativeChunk));
            Assert.That(_store.GetBlock(lastBlockOfChunk), Is.EqualTo(BlockType.Sand));
            Assert.That(_store.IsResident(int3.zero), Is.False);
        }
    }
}
