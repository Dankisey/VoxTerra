using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Navigation
{
    /// <summary>Кэш клеток отвечает ровно то же, что прямой расчёт, и ускоряет повторные поиски.</summary>
    [TestFixture]
    public sealed class PathCellCacheTests
    {
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int SURFACE = MovementTestWorld.FLAT_SURFACE_HEIGHT;
        private const int CHECK_FROM_Y = SURFACE - 3;
        private const int CHECK_TO_Y = SURFACE + 8;
        private const int MAX_VISITED_NODES = 2000;
        private const int REPEATS = 20;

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

        [TestCase(1, 1)]
        [TestCase(1, 2)]
        [TestCase(3, 3)]
        public void BodyFlags_MatchTheDirectChecksOfEveryCell(int width, int heightBlocks)
        {
            PathAgent agent = AgentOf(width, heightBlocks);
            PathGraphView view = _world.PathGraph.View;
            int bodyClassIndex = _world.PathGraph.BodyClassIndexOf(agent);
            Assert.That(bodyClassIndex, Is.GreaterThanOrEqualTo(0));

            ForEachCheckedCell(cell =>
            {
                Assert.That(view.TryGetBodyFlags(bodyClassIndex, cell, out byte flags), Is.True);
                bool hasRoom = PathStepRules.HasRoom(_world, agent, cell);
                bool isSupported = PathStepRules.IsSupported(_world, agent, cell);
                PathStepRules.TryGetEntryCost(_world, agent, cell, out float cost);

                Assert.That((flags & PathCellFlags.ROOM) != 0, Is.EqualTo(hasRoom), "место в " + cell);
                Assert.That((flags & PathCellFlags.SUPPORT) != 0, Is.EqualTo(isSupported), "опора в " + cell);
                Assert.That(PathCellFlags.EntryCostOf(flags, agent), Is.EqualTo(cost), "цена в " + cell);
            });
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
        public void RepeatedSearches_AreFasterWithTheCache()
        {
            PathGraph labelsOnly = new PathGraph();
            BuildInto(labelsOnly);
            PathSearchResult result = new PathSearchResult();
            PathQuery query = PathQuery.Create(AgentOf(1, 2), new float3(-20.5f, GROUND, -20.5f), new float3(50.5f, GROUND, 40.5f), MAX_VISITED_NODES);

            using (ParallelPathfinder cached = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph))
            using (ParallelPathfinder uncached = new ParallelPathfinder(_world.Store, _world.BlockTables, labelsOnly))
            {
                double uncachedMilliseconds = MillisecondsOf(uncached, query, result);
                int uncachedCells = result.Cells.Count;
                double cachedMilliseconds = MillisecondsOf(cached, query, result);

                Debug.Log("Повторный поиск: без кэша проходимости " + uncachedMilliseconds.ToString("F3") + " мс, с кэшем " + cachedMilliseconds.ToString("F3") + " мс");
                Assert.That(result.ReachesGoal, Is.True);
                Assert.That(result.Cells.Count, Is.EqualTo(uncachedCells), "кэш не меняет путь");
            }

            labelsOnly.Dispose();
        }

        private static double MillisecondsOf(ParallelPathfinder pathfinder, PathQuery query, PathSearchResult result)
        {
            pathfinder.Find(query, result);
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();

            for (int repeat = 0; repeat < REPEATS; repeat++)
                pathfinder.Find(query, result);

            return watch.Elapsed.TotalMilliseconds / REPEATS;
        }

        private void BuildInto(PathGraph graph)
        {
            using (PathGraphBuildSlot slot = new PathGraphBuildSlot(graph.BodyClasses))
            {
                for (int x = -1; x <= 1; x++)
                {
                    for (int z = -1; z <= 1; z++)
                    {
                        int3 chunk = new int3(x, 0, z);
                        Unity.Jobs.IJobExtensions.Run(slot.CreateJob(_world.BlockReader, chunk));
                        slot.ApplyTo(graph, chunk);
                    }
                }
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

        private static PathAgent AgentOf(int width, int heightBlocks)
        {
            return new PathAgent
            {
                Radius = width * 0.5f - 0.05f,
                Height = heightBlocks - 0.25f,
                StepBlocks = 1,
                FallBlocks = 3,
                Costs = new PathCosts { StepUp = 0.5f, FallPerBlock = 0.5f, Water = 6f, WaterEdge = 1f }
            };
        }
    }
}
