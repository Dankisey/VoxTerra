using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using NUnit.Framework;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.World
{

    [TestFixture]
    public sealed class TerrainGenerationTests
    {
        private const int GOLDEN_SEED = 12345;

        private readonly TerrainParams _terrain = new AuthoringComposition().Get<TerrainParamsFactory>().Create();

        private const uint GOLDEN_CHUNK_HASH = 368432738u;

        private readonly int3 _goldenChunk = new int3(0, 2, 0);
        private readonly BlockProperties _blockProperties;
        private readonly ChunkTestFactory _chunkTestFactory;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public TerrainGenerationTests()
        {
            _blockProperties = _testComposition.Get<BlockProperties>();
            _chunkTestFactory = _testComposition.Get<ChunkTestFactory>();
        }

        [Test]
        public void Terrain_MatchesGoldenHash()
        {
            NativeArray<byte> blocks = GenerateChunk(_goldenChunk, GOLDEN_SEED);

            try
            {
                Assert.That(_chunkTestFactory.HashOf(blocks), Is.EqualTo(GOLDEN_CHUNK_HASH));
            }
            finally
            {
                blocks.Dispose();
            }
        }

        [Test]
        public void Terrain_WithSameSeed_IsReproducedByteForByte()
        {
            NativeArray<byte> first = GenerateChunk(_goldenChunk, GOLDEN_SEED);
            NativeArray<byte> second = GenerateChunk(_goldenChunk, GOLDEN_SEED);

            try
            {
                for (int block = 0; block < first.Length; block++)
                    Assert.That(second[block], Is.EqualTo(first[block]), "Voxel " + block);
            }
            finally
            {
                first.Dispose();
                second.Dispose();
            }
        }

        [Test]
        public void Terrain_WithDifferentSeeds_DiffersEvenWhenSeedsAreAdjacent()
        {
            NativeArray<byte> first = GenerateChunk(_goldenChunk, 1);
            NativeArray<byte> second = GenerateChunk(_goldenChunk, 2);

            try
            {
                Assert.That(_chunkTestFactory.HashOf(second), Is.Not.EqualTo(_chunkTestFactory.HashOf(first)));
            }
            finally
            {
                first.Dispose();
                second.Dispose();
            }
        }

        [Test]
        public void SurfaceHeight_StaysInsideTerrainRange()
        {
            const int SAMPLE_STEP = 37;
            const int SAMPLE_COUNT = 64;

            int lowest = _terrain.BaseHeight - _terrain.Amplitude;
            int highest = _terrain.BaseHeight + _terrain.Amplitude;

            for (int sample = -SAMPLE_COUNT; sample < SAMPLE_COUNT; sample++)
            {
                float2 column = new float2(sample * SAMPLE_STEP, -sample * SAMPLE_STEP);
                int height = default(TerrainShape).SurfaceHeight(column, GOLDEN_SEED, _terrain);

                Assert.That(height, Is.InRange(lowest, highest));
                Assert.That(height, Is.InRange(_terrain.BedrockHeight, WorldConstants.WORLD_HEIGHT_BLOCKS - 1));
            }
        }

        [Test]
        public void Bedrock_IsStoneWhateverTheSurfaceIs()
        {
            const int LOW_SURFACE = 1;
            const int HIGH_SURFACE = 200;

            Assert.That(default(TerrainShape).BlockAt(0, LOW_SURFACE, _terrain), Is.EqualTo(BlockType.Stone));
            Assert.That(default(TerrainShape).BlockAt(0, HIGH_SURFACE, _terrain), Is.EqualTo(BlockType.Stone));
        }

        [Test]
        public void SurfaceBlock_IsSandBelowSeaLevelAndGrassAbove()
        {
            int belowSea = _terrain.SeaLevel - 1;
            int aboveSea = _terrain.SeaLevel + 1;

            Assert.That(default(TerrainShape).BlockAt(belowSea, belowSea, _terrain), Is.EqualTo(BlockType.Sand));
            Assert.That(default(TerrainShape).BlockAt(aboveSea, aboveSea, _terrain), Is.EqualTo(BlockType.Grass));
            Assert.That(default(TerrainShape).BlockAt(aboveSea + 1, aboveSea, _terrain), Is.EqualTo(BlockType.Air));
            Assert.That(default(TerrainShape).BlockAt(aboveSea - 1, aboveSea, _terrain), Is.EqualTo(BlockType.Dirt));
            Assert.That(default(TerrainShape).BlockAt(aboveSea - _terrain.SoilDepth - 1, aboveSea, _terrain), Is.EqualTo(BlockType.Stone));
        }

        [Test]
        public void Column_IsFilledWithWaterFromTheSurfaceUpToSeaLevel()
        {
            const int SUNKEN_SURFACE = 50;

            Assert.That(default(TerrainShape).BlockAt(SUNKEN_SURFACE, SUNKEN_SURFACE, _terrain), Is.EqualTo(BlockType.Sand));
            Assert.That(default(TerrainShape).BlockAt(SUNKEN_SURFACE + 1, SUNKEN_SURFACE, _terrain), Is.EqualTo(BlockType.Water));
            Assert.That(default(TerrainShape).BlockAt(_terrain.SeaLevel, SUNKEN_SURFACE, _terrain), Is.EqualTo(BlockType.Water));
            Assert.That(default(TerrainShape).BlockAt(_terrain.SeaLevel + 1, SUNKEN_SURFACE, _terrain), Is.EqualTo(BlockType.Air));
        }

        [Test]
        public void ColumnAboveSeaLevel_HoldsNoWaterAtAll()
        {
            const int HILL_SURFACE = 80;

            for (int y = HILL_SURFACE + 1; y < WorldConstants.WORLD_HEIGHT_BLOCKS; y++)
                Assert.That(default(TerrainShape).BlockAt(y, HILL_SURFACE, _terrain), Is.EqualTo(BlockType.Air), "Height " + y);
        }

        [Test]
        public void Caves_StayInsideTheirVerticalRange()
        {
            const int SURFACE = 100;

            int justBelowFloor = _terrain.CaveMinY - 1;
            int justBelowCeiling = SURFACE - _terrain.CaveSurfaceMargin + 1;

            Assert.That(default(TerrainShape).IsCaveAt(new int3(0, justBelowFloor, 0), SURFACE, GOLDEN_SEED, _terrain), Is.False);
            Assert.That(default(TerrainShape).IsCaveAt(new int3(0, justBelowCeiling, 0), SURFACE, GOLDEN_SEED, _terrain), Is.False);
        }

        [Test]
        public void UndergroundChunk_HasSomeCavesButIsNotHollow()
        {
            const float MINIMUM_AIR_FRACTION = 0.005f;
            const float MAXIMUM_AIR_FRACTION = 0.6f;

            NativeArray<byte> blocks = GenerateChunk(new int3(0, 1, 0), GOLDEN_SEED);

            try
            {
                float airFraction = (float)CountOf(blocks, BlockType.Air) / blocks.Length;

                Assert.That(airFraction, Is.InRange(MINIMUM_AIR_FRACTION, MAXIMUM_AIR_FRACTION));
            }
            finally
            {
                blocks.Dispose();
            }
        }

        [Test]
        public void BedrockLayer_SurvivesTheCaves()
        {
            NativeArray<byte> blocks = GenerateChunk(int3.zero, GOLDEN_SEED);

            try
            {
                for (int z = 0; z < WorldConstants.CHUNK_SIZE; z++)
                {
                    for (int x = 0; x < WorldConstants.CHUNK_SIZE; x++)
                        Assert.That(BlockAt(blocks, new int3(x, 0, z)), Is.EqualTo(BlockType.Stone));
                }
            }
            finally
            {
                blocks.Dispose();
            }
        }

        [Test]
        public void FlatWorld_HasStoneBelowSurfaceGrassOnItAndAirAbove()
        {
            const int SURFACE_HEIGHT = 10;

            NativeArray<byte> blocks = new NativeArray<byte>(WorldConstants.CHUNK_VOLUME, Allocator.Persistent);

            try
            {
                FlatWorldGenerationJob job = new FlatWorldGenerationJob
                {
                    ChunkCoordinate = int3.zero,
                    SurfaceHeight = SURFACE_HEIGHT,
                    Blocks = blocks
                };

                job.Run();

                Assert.That(BlockAt(blocks, new int3(0, SURFACE_HEIGHT - 1, 0)), Is.EqualTo(BlockType.Stone));
                Assert.That(BlockAt(blocks, new int3(0, SURFACE_HEIGHT, 0)), Is.EqualTo(BlockType.Grass));
                Assert.That(BlockAt(blocks, new int3(0, SURFACE_HEIGHT + 1, 0)), Is.EqualTo(BlockType.Air));
            }
            finally
            {
                blocks.Dispose();
            }
        }

        [Test]
        public void FlatWorld_ChunkAboveSurface_IsUniformAirAndTakesNoSlot()
        {
            const int SURFACE_HEIGHT = 10;
            const int SLOT_CAPACITY = 4;

            ChunkStore store = new ChunkStore(SLOT_CAPACITY);
            NativeArray<byte> blocks = new NativeArray<byte>(WorldConstants.CHUNK_VOLUME, Allocator.Persistent);

            try
            {
                int3 chunkAboveSurface = new int3(0, 1, 0);

                FlatWorldGenerationJob job = new FlatWorldGenerationJob
                {
                    ChunkCoordinate = chunkAboveSurface,
                    SurfaceHeight = SURFACE_HEIGHT,
                    Blocks = blocks
                };

                job.Run();
                store.StoreGenerated(chunkAboveSurface, blocks);

                Assert.That(store.FreeSlotCount, Is.EqualTo(SLOT_CAPACITY));
                Assert.That(store.GetBlock(new int3(0, WorldConstants.CHUNK_SIZE, 0)), Is.EqualTo(BlockType.Air));
            }
            finally
            {
                blocks.Dispose();
                store.Dispose();
            }
        }

        private int CountOf(NativeArray<byte> blocks, BlockType blockType)
        {
            int count = 0;

            for (int block = 0; block < blocks.Length; block++)
            {
                if (blocks[block] == (byte)blockType)
                    count++;
            }

            return count;
        }

        private BlockType BlockAt(NativeArray<byte> blocks, int3 localPosition)
        {
            return (BlockType)blocks[default(PackedVoxels).IndexOf(localPosition)];
        }

        [Test]
        public void TestCourse_RaisesWallsOfKnownHeightAboveAFlatPad()
        {
            TerrainParams course = _terrain;
            course.TestCourse = TestCourse.ON;
            int pad = default(TerrainShape).SurfaceHeight(float2.zero, GOLDEN_SEED, _terrain);

            Assert.That(default(TerrainShape).SurfaceHeight(new float2(5f, 0f), GOLDEN_SEED, course), Is.EqualTo(pad), "Platform");
            Assert.That(
                default(TerrainShape).SurfaceHeight(new float2(17f, 0f), GOLDEN_SEED, course), Is.EqualTo(pad + 2), "Mantle ledge");
            Assert.That(
                default(TerrainShape).SurfaceHeight(new float2(33f, -5f), GOLDEN_SEED, course), Is.EqualTo(pad + 6), "Climbing wall");
            Assert.That(
                default(TerrainShape).SurfaceHeight(new float2(17f, 9f), GOLDEN_SEED, course), Is.EqualTo(pad), "Side route around the wall");

            float2 outside = new float2(80f, 0f);
            Assert.That(
                default(TerrainShape).SurfaceHeight(outside, GOLDEN_SEED, course),
                Is.EqualTo(default(TerrainShape).SurfaceHeight(outside, GOLDEN_SEED, _terrain)),
                "Terrain outside the course is unchanged"
            );
        }

        [Test]
        public void TestCourse_HasAPoolFlushWithThePadDeeperThanAPlayer()
        {
            TerrainParams course = _terrain;
            course.TestCourse = TestCourse.ON;
            int pad = default(TerrainShape).SurfaceHeight(float2.zero, GOLDEN_SEED, _terrain);
            int3 surface = new int3(20, pad, -10);
            int3 chunk = default(ChunkCoordinates).ToChunk(surface);
            NativeArray<byte> blocks = GenerateChunk(chunk, GOLDEN_SEED, course);

            try
            {
                int3 origin = default(ChunkCoordinates).ToWorldOrigin(chunk);

                for (int depth = 0; depth < 4; depth++)
                    Assert.That(BlockAt(blocks, surface - new int3(0, depth, 0) - origin), Is.EqualTo(BlockType.Water), "Water at depth " + depth);

                Assert.That(BlockAt(blocks, surface + new int3(0, 1, 0) - origin), Is.EqualTo(BlockType.Air), "Air above water");
            }
            finally
            {
                blocks.Dispose();
            }
        }

        [Test]
        public void TestCourse_IsBuiltByTheGenerationJob()
        {
            TerrainParams course = _terrain;
            course.TestCourse = TestCourse.ON;
            int pad = default(TerrainShape).SurfaceHeight(float2.zero, GOLDEN_SEED, _terrain);
            int3 wallTop = new int3(17, pad + 1, 0);
            int3 chunk = default(ChunkCoordinates).ToChunk(wallTop);
            NativeArray<byte> blocks = GenerateChunk(chunk, GOLDEN_SEED, course);

            try
            {
                int3 local = wallTop - default(ChunkCoordinates).ToWorldOrigin(chunk);
                BlockType block = (BlockType)blocks[default(PackedVoxels).IndexOf(local.x, local.y, local.z)];

                Assert.That(_blockProperties.IsSolid[(int)block], Is.True);
            }
            finally
            {
                blocks.Dispose();
            }
        }

        [Test]
        public void TestCourse_HangsAShallowAndADeepOverhangBeforeItsLastWall()
        {
            TerrainParams course = _terrain;
            course.TestCourse = TestCourse.ON;
            int pad = default(TerrainShape).TestCoursePadHeight(GOLDEN_SEED, _terrain);
            int overhangY = pad + 6;

            Assert.That(IsSolidInCourse(new int3(53, overhangY, -3), course), Is.True, "One-block overhang");
            Assert.That(IsSolidInCourse(new int3(52, overhangY, -3), course), Is.False, "One-block overhang is no deeper");
            Assert.That(IsSolidInCourse(new int3(52, overhangY, 3), course), Is.True, "Two-block overhang");
            Assert.That(IsSolidInCourse(new int3(53, overhangY - 1, -3), course), Is.False, "Empty below the overhang");
        }

        [Test]
        public void TestCourse_RaisesAnUpdraftFromTheGroundBesideThePad()
        {
            TerrainParams course = _terrain;
            course.TestCourse = TestCourse.ON;
            int pad = default(TerrainShape).TestCoursePadHeight(GOLDEN_SEED, _terrain);

            Assert.That(BlockInCourse(new int3(33, pad + 20, 20), course), Is.EqualTo(BlockType.Updraft), "Pillar above ground");
            Assert.That(BlockInCourse(new int3(33, pad + 41, 20), course), Is.EqualTo(BlockType.Air), "Air above the pillar");
            Assert.That(BlockInCourse(new int3(33, pad + 20, 0), course), Is.EqualTo(BlockType.Air), "No updraft above the platform");
        }

        [Test]
        public void TestCourse_HasADryTwoBlockJumpGapWithSolidBanks()
        {
            TerrainParams course = _terrain;
            course.TestCourse = TestCourse.ON;
            int pad = default(TerrainShape).TestCoursePadHeight(GOLDEN_SEED, _terrain);

            for (int depth = 0; depth < 4; depth++)
            {
                Assert.That(BlockInCourse(new int3(46, pad - depth, 10), course), Is.EqualTo(BlockType.Air));
                Assert.That(BlockInCourse(new int3(47, pad - depth, 10), course), Is.EqualTo(BlockType.Air));
            }

            Assert.That(BlockInCourse(new int3(46, pad - 4, 10), course), Is.EqualTo(BlockType.Stone), "Bottom is below the allowed drop");
            Assert.That(IsSolidInCourse(new int3(45, pad, 10), course), Is.True, "Takeoff");
            Assert.That(IsSolidInCourse(new int3(48, pad, 10), course), Is.True, "Landing");
            Assert.That(IsSolidInCourse(new int3(46, pad, 7), course), Is.True, "Ditch starts beside the walls");
        }

        private BlockType BlockInCourse(int3 worldPosition, TerrainParams course)
        {
            int3 chunk = default(ChunkCoordinates).ToChunk(worldPosition);
            NativeArray<byte> blocks = GenerateChunk(chunk, GOLDEN_SEED, course);

            try
            {
                return (BlockType)blocks[default(PackedVoxels).IndexOf(default(ChunkCoordinates).ToLocal(worldPosition))];
            }
            finally
            {
                blocks.Dispose();
            }
        }

        private bool IsSolidInCourse(int3 worldPosition, TerrainParams course)
        {
            int3 chunk = default(ChunkCoordinates).ToChunk(worldPosition);
            NativeArray<byte> blocks = GenerateChunk(chunk, GOLDEN_SEED, course);

            try
            {
                BlockType block = (BlockType)blocks[default(PackedVoxels).IndexOf(default(ChunkCoordinates).ToLocal(worldPosition))];

                return _testComposition.Get<BlockProperties>().IsSolid[(int)block];
            }
            finally
            {
                blocks.Dispose();
            }
        }

        private NativeArray<byte> GenerateChunk(int3 chunkCoordinate, int seed)
        {
            return GenerateChunk(chunkCoordinate, seed, _terrain);
        }

        private NativeArray<byte> GenerateChunk(int3 chunkCoordinate, int seed, TerrainParams terrain)
        {
            NativeArray<byte> blocks = new NativeArray<byte>(WorldConstants.CHUNK_VOLUME, Allocator.Persistent);

            TerrainGenerationJob job = new TerrainGenerationJob
            {
                ChunkCoordinate = chunkCoordinate,
                Seed = seed,
                Terrain = terrain,
                Blocks = blocks
            };

            job.Run();

            return blocks;
        }
    }
}
