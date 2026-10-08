using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using NUnit.Framework;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Tests.World
{
    /// <summary>
    /// Генерация мира: детерминизм, влияние сида, границы рельефа и коренная порода.
    /// </summary>
    /// <remarks>
    /// Ландшафт по сети не едет — каждый участник генерирует его сам из сида. Поэтому любое
    /// незамеченное изменение генератора превращается в дырку в земле у одного игрока
    /// и стену у другого, причём обнаруживается это уже в игре. Тест золотого хэша здесь
    /// самый ценный: он ловит такое изменение в момент, когда его сделали.
    ///
    /// Задания выполняются через <c>Run</c>, а не планируются: тесту нужен результат
    /// немедленно, а планировщик добавил бы зависимость от состояния редактора.
    /// </remarks>
    [TestFixture]
    public sealed class TerrainGenerationTests
    {
        private const int GOLDEN_SEED = 12345;

        /// <summary>
        /// Параметры рельефа задаются здесь, а не читаются из ассета. Это требование, а не
        /// небрежность: тест обязан ловить изменение алгоритма, а если он возьмёт числа
        /// из <c>TerrainSettings.asset</c>, то покраснеет от любой правки в инспекторе
        /// и перестанет что-либо значить.
        /// </summary>
        private static readonly TerrainParams Terrain = TerrainParams.Default;

        /// <summary>
        /// Хэш чанка (0, 2, 0) с сидом <see cref="GOLDEN_SEED"/>. Посчитан один раз; расхождение
        /// означает, что генератор изменился — вместе с ним обязана вырасти
        /// <c>TerrainShape.GENERATOR_VERSION</c>. Значение обновлялось при появлении пещер
        /// и воды: тогда генератор изменился намеренно, и версия выросла до 2.
        /// </summary>
        private const uint GOLDEN_CHUNK_HASH = 368432738u;

        private static readonly int3 GoldenChunk = new int3(0, 2, 0);

        [Test]
        public void Terrain_MatchesGoldenHash()
        {
            NativeArray<byte> blocks = GenerateChunk(GoldenChunk, GOLDEN_SEED);

            try
            {
                Assert.That(ChunkTestFactory.HashOf(blocks), Is.EqualTo(GOLDEN_CHUNK_HASH));
            }
            finally
            {
                blocks.Dispose();
            }
        }

        [Test]
        public void Terrain_WithSameSeed_IsReproducedByteForByte()
        {
            NativeArray<byte> first = GenerateChunk(GoldenChunk, GOLDEN_SEED);
            NativeArray<byte> second = GenerateChunk(GoldenChunk, GOLDEN_SEED);

            try
            {
                for (int block = 0; block < first.Length; block++)
                    Assert.That(second[block], Is.EqualTo(first[block]), "Воксель " + block);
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
            NativeArray<byte> first = GenerateChunk(GoldenChunk, 1);
            NativeArray<byte> second = GenerateChunk(GoldenChunk, 2);

            try
            {
                Assert.That(ChunkTestFactory.HashOf(second), Is.Not.EqualTo(ChunkTestFactory.HashOf(first)));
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

            int lowest = Terrain.BaseHeight - Terrain.Amplitude;
            int highest = Terrain.BaseHeight + Terrain.Amplitude;

            for (int sample = -SAMPLE_COUNT; sample < SAMPLE_COUNT; sample++)
            {
                float2 column = new float2(sample * SAMPLE_STEP, -sample * SAMPLE_STEP);
                int height = TerrainShape.SurfaceHeight(column, GOLDEN_SEED, Terrain);

                Assert.That(height, Is.InRange(lowest, highest));
                Assert.That(height, Is.InRange(Terrain.BedrockHeight, WorldConstants.WORLD_HEIGHT_BLOCKS - 1));
            }
        }

        [Test]
        public void Bedrock_IsStoneWhateverTheSurfaceIs()
        {
            const int LOW_SURFACE = 1;
            const int HIGH_SURFACE = 200;

            Assert.That(TerrainShape.BlockAt(0, LOW_SURFACE, Terrain), Is.EqualTo(BlockType.Stone));
            Assert.That(TerrainShape.BlockAt(0, HIGH_SURFACE, Terrain), Is.EqualTo(BlockType.Stone));
        }

        [Test]
        public void SurfaceBlock_IsSandBelowSeaLevelAndGrassAbove()
        {
            int belowSea = Terrain.SeaLevel - 1;
            int aboveSea = Terrain.SeaLevel + 1;

            Assert.That(TerrainShape.BlockAt(belowSea, belowSea, Terrain), Is.EqualTo(BlockType.Sand));
            Assert.That(TerrainShape.BlockAt(aboveSea, aboveSea, Terrain), Is.EqualTo(BlockType.Grass));
            Assert.That(TerrainShape.BlockAt(aboveSea + 1, aboveSea, Terrain), Is.EqualTo(BlockType.Air));
            Assert.That(TerrainShape.BlockAt(aboveSea - 1, aboveSea, Terrain), Is.EqualTo(BlockType.Dirt));
            Assert.That(TerrainShape.BlockAt(aboveSea - Terrain.SoilDepth - 1, aboveSea, Terrain), Is.EqualTo(BlockType.Stone));
        }

        [Test]
        public void Column_IsFilledWithWaterFromTheSurfaceUpToSeaLevel()
        {
            const int SUNKEN_SURFACE = 50;

            Assert.That(TerrainShape.BlockAt(SUNKEN_SURFACE, SUNKEN_SURFACE, Terrain), Is.EqualTo(BlockType.Sand));
            Assert.That(TerrainShape.BlockAt(SUNKEN_SURFACE + 1, SUNKEN_SURFACE, Terrain), Is.EqualTo(BlockType.Water));
            Assert.That(TerrainShape.BlockAt(Terrain.SeaLevel, SUNKEN_SURFACE, Terrain), Is.EqualTo(BlockType.Water));
            Assert.That(TerrainShape.BlockAt(Terrain.SeaLevel + 1, SUNKEN_SURFACE, Terrain), Is.EqualTo(BlockType.Air));
        }

        [Test]
        public void ColumnAboveSeaLevel_HoldsNoWaterAtAll()
        {
            const int HILL_SURFACE = 80;

            for (int y = HILL_SURFACE + 1; y < WorldConstants.WORLD_HEIGHT_BLOCKS; y++)
                Assert.That(TerrainShape.BlockAt(y, HILL_SURFACE, Terrain), Is.EqualTo(BlockType.Air), "Высота " + y);
        }

        [Test]
        public void Caves_StayInsideTheirVerticalRange()
        {
            const int SURFACE = 100;

            int justBelowFloor = Terrain.CaveMinY - 1;
            int justBelowCeiling = SURFACE - Terrain.CaveSurfaceMargin + 1;

            Assert.That(TerrainShape.IsCaveAt(new int3(0, justBelowFloor, 0), SURFACE, GOLDEN_SEED, Terrain), Is.False);
            Assert.That(TerrainShape.IsCaveAt(new int3(0, justBelowCeiling, 0), SURFACE, GOLDEN_SEED, Terrain), Is.False);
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

        private static int CountOf(NativeArray<byte> blocks, BlockType blockType)
        {
            int count = 0;

            for (int block = 0; block < blocks.Length; block++)
            {
                if (blocks[block] == (byte)blockType)
                    count++;
            }

            return count;
        }

        private static BlockType BlockAt(NativeArray<byte> blocks, int3 localPosition)
        {
            return (BlockType)blocks[PackedVoxels.IndexOf(localPosition)];
        }

        [Test]
        public void TestCourse_RaisesWallsOfKnownHeightAboveAFlatPad()
        {
            TerrainParams course = Terrain;
            course.TestCourse = TestCourse.ON;
            int pad = TerrainShape.SurfaceHeight(float2.zero, GOLDEN_SEED, Terrain);

            Assert.That(TerrainShape.SurfaceHeight(new float2(5f, 0f), GOLDEN_SEED, course), Is.EqualTo(pad), "площадка");
            Assert.That(TerrainShape.SurfaceHeight(new float2(17f, 0f), GOLDEN_SEED, course), Is.EqualTo(pad + 2), "уступ для подтягивания");
            Assert.That(TerrainShape.SurfaceHeight(new float2(33f, -5f), GOLDEN_SEED, course), Is.EqualTo(pad + 6), "стена для лазания");
            Assert.That(TerrainShape.SurfaceHeight(new float2(17f, 9f), GOLDEN_SEED, course), Is.EqualTo(pad), "обход стены сбоку");

            float2 outside = new float2(80f, 0f);
            Assert.That(
                TerrainShape.SurfaceHeight(outside, GOLDEN_SEED, course),
                Is.EqualTo(TerrainShape.SurfaceHeight(outside, GOLDEN_SEED, Terrain)),
                "за полигоном рельеф прежний"
            );
        }

        [Test]
        public void TestCourse_HasAPoolFlushWithThePadDeeperThanAPlayer()
        {
            TerrainParams course = Terrain;
            course.TestCourse = TestCourse.ON;
            int pad = TerrainShape.SurfaceHeight(float2.zero, GOLDEN_SEED, Terrain);
            int3 surface = new int3(20, pad, -10);
            int3 chunk = ChunkCoordinates.ToChunk(surface);
            NativeArray<byte> blocks = GenerateChunk(chunk, GOLDEN_SEED, course);

            try
            {
                int3 origin = ChunkCoordinates.ToWorldOrigin(chunk);

                for (int depth = 0; depth < 4; depth++)
                    Assert.That(BlockAt(blocks, surface - new int3(0, depth, 0) - origin), Is.EqualTo(BlockType.Water), "вода на глубине " + depth);

                Assert.That(BlockAt(blocks, surface + new int3(0, 1, 0) - origin), Is.EqualTo(BlockType.Air), "над водой воздух");
            }
            finally
            {
                blocks.Dispose();
            }
        }

        [Test]
        public void TestCourse_IsBuiltByTheGenerationJob()
        {
            TerrainParams course = Terrain;
            course.TestCourse = TestCourse.ON;
            int pad = TerrainShape.SurfaceHeight(float2.zero, GOLDEN_SEED, Terrain);
            int3 wallTop = new int3(17, pad + 1, 0);
            int3 chunk = ChunkCoordinates.ToChunk(wallTop);
            NativeArray<byte> blocks = GenerateChunk(chunk, GOLDEN_SEED, course);

            try
            {
                int3 local = wallTop - ChunkCoordinates.ToWorldOrigin(chunk);
                BlockType block = (BlockType)blocks[PackedVoxels.IndexOf(local.x, local.y, local.z)];

                Assert.That(BlockProperties.IsSolid[(int)block], Is.True);
            }
            finally
            {
                blocks.Dispose();
            }
        }

        [Test]
        public void TestCourse_HangsAShallowAndADeepOverhangBeforeItsLastWall()
        {
            TerrainParams course = Terrain;
            course.TestCourse = TestCourse.ON;
            int pad = TerrainShape.TestCoursePadHeight(GOLDEN_SEED, Terrain);
            int overhangY = pad + 6;

            Assert.That(IsSolidInCourse(new int3(53, overhangY, -3), course), Is.True, "карниз в блок");
            Assert.That(IsSolidInCourse(new int3(52, overhangY, -3), course), Is.False, "карниз в блок не глубже");
            Assert.That(IsSolidInCourse(new int3(52, overhangY, 3), course), Is.True, "карниз в два блока");
            Assert.That(IsSolidInCourse(new int3(53, overhangY - 1, -3), course), Is.False, "под карнизом пусто");
        }

        [Test]
        public void TestCourse_RaisesAnUpdraftFromTheGroundBesideThePad()
        {
            TerrainParams course = Terrain;
            course.TestCourse = TestCourse.ON;
            int pad = TerrainShape.TestCoursePadHeight(GOLDEN_SEED, Terrain);

            Assert.That(BlockInCourse(new int3(33, pad + 20, 20), course), Is.EqualTo(BlockType.Updraft), "столб над землёй");
            Assert.That(BlockInCourse(new int3(33, pad + 41, 20), course), Is.EqualTo(BlockType.Air), "выше столба воздух");
            Assert.That(BlockInCourse(new int3(33, pad + 20, 0), course), Is.EqualTo(BlockType.Air), "над площадкой потока нет");
        }

        [Test]
        public void TestCourse_HasADryTwoBlockJumpGapWithSolidBanks()
        {
            TerrainParams course = Terrain;
            course.TestCourse = TestCourse.ON;
            int pad = TerrainShape.TestCoursePadHeight(GOLDEN_SEED, Terrain);

            for (int depth = 0; depth < 4; depth++)
            {
                Assert.That(BlockInCourse(new int3(46, pad - depth, 10), course), Is.EqualTo(BlockType.Air));
                Assert.That(BlockInCourse(new int3(47, pad - depth, 10), course), Is.EqualTo(BlockType.Air));
            }

            Assert.That(BlockInCourse(new int3(46, pad - 4, 10), course), Is.EqualTo(BlockType.Stone), "дно ниже разрешённого схода");
            Assert.That(IsSolidInCourse(new int3(45, pad, 10), course), Is.True, "отрыв");
            Assert.That(IsSolidInCourse(new int3(48, pad, 10), course), Is.True, "посадка");
            Assert.That(IsSolidInCourse(new int3(46, pad, 7), course), Is.True, "ров начинается сбоку от стен");
        }

        private static BlockType BlockInCourse(int3 worldPosition, TerrainParams course)
        {
            int3 chunk = ChunkCoordinates.ToChunk(worldPosition);
            NativeArray<byte> blocks = GenerateChunk(chunk, GOLDEN_SEED, course);

            try
            {
                return (BlockType)blocks[PackedVoxels.IndexOf(ChunkCoordinates.ToLocal(worldPosition))];
            }
            finally
            {
                blocks.Dispose();
            }
        }

        private static bool IsSolidInCourse(int3 worldPosition, TerrainParams course)
        {
            int3 chunk = ChunkCoordinates.ToChunk(worldPosition);
            NativeArray<byte> blocks = GenerateChunk(chunk, GOLDEN_SEED, course);

            try
            {
                BlockType block = (BlockType)blocks[PackedVoxels.IndexOf(ChunkCoordinates.ToLocal(worldPosition))];

                return BlockProperties.IsSolid[(int)block];
            }
            finally
            {
                blocks.Dispose();
            }
        }

        private static NativeArray<byte> GenerateChunk(int3 chunkCoordinate, int seed)
        {
            return GenerateChunk(chunkCoordinate, seed, Terrain);
        }

        private static NativeArray<byte> GenerateChunk(int3 chunkCoordinate, int seed, TerrainParams terrain)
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
