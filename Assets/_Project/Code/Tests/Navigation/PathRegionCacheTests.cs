using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Tests.Navigation
{
    /// <summary>Кэш областей клеток отвечает ровно то же, что разметка куска при поиске.</summary>
    [TestFixture]
    public sealed class PathRegionCacheTests
    {
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int SURFACE = MovementTestWorld.FLAT_SURFACE_HEIGHT;
        private const int CHECK_FROM_Y = SURFACE - 3;
        private const int CHECK_TO_Y = SURFACE + 8;

        private MovementTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            PlaceRoughGround();
            _world.BuildPathGraph();
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void RegionKeys_MatchTheLabelingOfEveryCell()
        {
            PathGraphView view = _world.PathGraph.View;
            NativeHashMap<int3, PathCellFact> facts = new NativeHashMap<int3, PathCellFact>(1024, Allocator.Temp);
            NativeArray<int> parents = new NativeArray<int>(PathGraphLimits.PIECE_VOLUME, Allocator.Temp);
            NativeList<PathStep> steps = new NativeList<PathStep>(16, Allocator.Temp);
            NativeHashSet<int3> labeled = new NativeHashSet<int3>(64, Allocator.Temp);
            NativeHashMap<int3, int3> keys = new NativeHashMap<int3, int3>(4096, Allocator.Temp);
            NativeHashMap<int3, float4> sums = new NativeHashMap<int3, float4>(256, Allocator.Temp);
            PathCellFacts<Shared.World.Chunks.ChunkBlockReader> regionCells =
                new PathCellFacts<Shared.World.Chunks.ChunkBlockReader>(_world.BlockReader, PathGraphLimits.RegionBody(), facts);

            ForEachCheckedCell(cell =>
            {
                Assert.That(view.TryGetRegionKey(cell, out int3 cachedKey, out bool isStandable), Is.True);
                bool hasKey = PathRegionLabeler.TryGetKey(ref regionCells, cell, parents, steps, labeled, keys, sums, out int3 labeledKey);

                Assert.That(isStandable, Is.EqualTo(hasKey), "стоит ли тело в " + cell);

                if (hasKey)
                    Assert.That(cachedKey, Is.EqualTo(labeledKey), "область " + cell);
            });

            facts.Dispose();
            parents.Dispose();
            steps.Dispose();
            labeled.Dispose();
            keys.Dispose();
            sums.Dispose();
        }

        [Test]
        public void FlatWorld_StoresRegionsOnlyForPiecesWithGround()
        {
            using (MovementTestWorld flat = new MovementTestWorld())
            {
                flat.BuildPathGraph();
                const int CHUNKS = 9;
                const int GROUND_PIECES_PER_CHUNK = 16;

                Assert.That(flat.PathGraph.LabeledPieceCount, Is.EqualTo(CHUNKS * GROUND_PIECES_PER_CHUNK), "только слой кусков с полом");
            }
        }

        [Test]
        public void UniformChunks_StoneHoldsNothingAndAirHoldsItsBottomOnTheChunkBelow()
        {
            using (MovementTestWorld world = new MovementTestWorld())
            {
                world.AddAirLayerAbove();
                world.PlaceWall(new int3(32, 0, 32), new int3(63, 31, 63), BlockType.Stone);
                world.BuildPathGraph();
                PathGraphView view = world.PathGraph.View;

                Assert.That(world.Store.TryGetUniformType(new int3(1, 0, 1), out BlockType stone) && stone == BlockType.Stone, Is.True);
                Assert.That(world.Store.TryGetUniformType(new int3(1, 1, 1), out BlockType air) && air == BlockType.Air, Is.True);

                Assert.That(view.TryGetRegionKey(new int3(40, 20, 40), out _, out bool isStandableInStone), Is.True);
                Assert.That(isStandableInStone, Is.False, "в сплошном камне стоять негде");
                Assert.That(view.TryGetRegionKey(new int3(40, 32, 40), out _, out bool isStandableOnTop), Is.True);
                Assert.That(isStandableOnTop, Is.True, "на верхней грани каменного чанка стоят, ступни — в воздушном чанке выше");
                Assert.That(view.TryGetRegionKey(new int3(40, 40, 40), out _, out bool isStandableInAir), Is.True);
                Assert.That(isStandableInAir, Is.False, "в воздухе без опоры стоять негде");
                Assert.That(view.TryGetRegionKey(new int3(0, 32, 0), out _, out bool isStandableAboveAir), Is.True);
                Assert.That(isStandableAboveAir, Is.False, "воздушный чанк над неполным чанком: под нижним слоем воздух");
            }
        }

        /// <remarks>Ступени, стены, яма, вода и навес — всё, что различает флаги и области.</remarks>
        private void PlaceRoughGround()
        {
            _world.PlaceWall(new int3(2, GROUND, -6), new int3(9, GROUND, 6), BlockType.Stone);
            _world.PlaceWall(new int3(6, GROUND + 1, -6), new int3(9, GROUND + 3, 6), BlockType.Stone);
            _world.PlaceWall(new int3(-10, SURFACE - 2, -4), new int3(-4, SURFACE, 4), BlockType.Air);
            _world.PlaceWall(new int3(-10, SURFACE - 2, -4), new int3(-7, SURFACE - 2, 4), BlockType.Water);
            _world.PlaceWall(new int3(12, GROUND + 2, 10), new int3(20, GROUND + 2, 18), BlockType.Stone);
            _world.PlaceWall(new int3(-20, GROUND, 20), new int3(-20, GROUND + 4, 31), BlockType.Stone);
        }

        private static void ForEachCheckedCell(System.Action<int3> check)
        {
            for (int y = CHECK_FROM_Y; y <= CHECK_TO_Y; y++)
            {
                for (int z = -24; z <= 40; z++)
                {
                    for (int x = -24; x <= 40; x++)
                        check(new int3(x, y, z));
                }
            }
        }
    }
}
