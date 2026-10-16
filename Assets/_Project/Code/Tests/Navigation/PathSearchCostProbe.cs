using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;

namespace _Project.Code.Tests.Navigation
{
    /// <summary>Замер времени и выделений поиска пути на постоянных сценах: до и после правок поиска.</summary>
    /// <remarks>
    /// Числа сравнимы только между прогонами этой же пробы на одной машине. Время — медиана пачки,
    /// выделения — прирост кучи Mono за все замеренные пачки без сборки мусора.
    /// </remarks>
    [Explicit("Замер, запускается вручную")]
    public sealed class PathSearchCostProbe
    {
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int WARMUP_RUNS = 10;
        private const int MEASURED_RUNS = 60;
        private const int SEARCH_LIMIT = 1000;
        private const int PACK_SIZE = 8;
        private const float WOLF_RADIUS = 0.45f;
        private const float WOLF_HEIGHT = 1.25f;
        private const float BAT_RADIUS = 0.35f;
        private const float BAT_HEIGHT = 0.75f;
        private const float BAT_HOVER = 1.5f;

        private readonly StringBuilder _report = new StringBuilder();

        [Test]
        public void ReportTheCostOfGroundAndFlightSearches()
        {
            _report.AppendLine("scenario | median ms | mean ms | visited | reaches | failure | waypoints | heap bytes | collections");
            MeasureGround();
            MeasureFlight();
            string report = _report.ToString();
            Debug.Log(report);
            TestContext.WriteLine(report);
        }

        private void MeasureGround()
        {
            using (MovementTestWorld world = new MovementTestWorld())
            {
                world.BuildPathGraph();

                using (ParallelPathfinder pathfinder = new ParallelPathfinder(world.Store, world.BlockTables, world.PathGraph))
                {
                    Measure("ground open 36 m", pathfinder, One(GroundQuery(-17.5f, 0.5f, 18.5f, 0.5f)));
                }
            }

            using (MovementTestWorld world = new MovementTestWorld())
            {
                // Яма без выхода: без графа поиск честно упирается в предел клеток.
                world.PlaceBlocksInBox(new int3(20, GROUND, -4), new int3(28, GROUND + 6, 4), BlockType.Stone);
                world.PlaceBlocksInBox(new int3(22, GROUND, -2), new int3(26, GROUND + 6, 2), BlockType.Air);

                using (ParallelPathfinder pathfinder = new ParallelPathfinder(world.Store, world.BlockTables, world.PathGraph))
                {
                    Measure("ground no path 1000", pathfinder, One(GroundQuery(0.5f, 0.5f, 24.5f, 0.5f)));
                    List<PathQuery> eight = new List<PathQuery>();

                    for (int index = 0; index < PACK_SIZE; index++)
                        eight.Add(GroundQuery(-index * 3f + 0.5f, -10.5f + index * 2f, 24.5f, 0.5f));

                    Measure("ground no path 1000 x8", pathfinder, eight);
                }
            }

            using (MovementTestWorld world = new MovementTestWorld())
            {
                world.PlaceBlocksInBox(new int3(8, GROUND, -12), new int3(8, GROUND + 3, 12), BlockType.Stone);
                world.BuildPathGraph();

                using (ParallelPathfinder pathfinder = new ParallelPathfinder(world.Store, world.BlockTables, world.PathGraph))
                {
                    List<PathQuery> pack = new List<PathQuery>();

                    for (int index = 0; index < PACK_SIZE; index++)
                        pack.Add(GroundQuery(0.5f + index % 2, -3.5f + index, 16.5f, 0.5f));

                    Measure("ground pack 8 around a wall", pathfinder, pack);
                }
            }
        }

        private void MeasureFlight()
        {
            using (MovementTestWorld world = new MovementTestWorld())
            {
                world.AddAirLayerAbove();

                using (ParallelPathfinder pathfinder = new ParallelPathfinder(world.Store, world.BlockTables, world.PathGraph))
                {
                    Measure("flight open 36 m", pathfinder, One(FlightQuery(-17.5f, GROUND + BAT_HOVER, 18.5f, false)));
                    Measure("flight high start 36 m", pathfinder, One(FlightQuery(-17.5f, GROUND + 9f, 18.5f, false)));
                }
            }

            using (MovementTestWorld world = new MovementTestWorld())
            {
                world.AddAirLayerAbove();
                world.PlaceBlocksInBox(new int3(4, GROUND, -4), new int3(8, GROUND + 3, 4), BlockType.Stone);
                world.PlaceBlocksInBox(new int3(14, GROUND, -6), new int3(14, GROUND + 14, 6), BlockType.Stone);

                using (ParallelPathfinder pathfinder = new ParallelPathfinder(world.Store, world.BlockTables, world.PathGraph))
                {
                    Measure("flight hill and tall wall", pathfinder, One(FlightQuery(-6.5f, GROUND + BAT_HOVER, 24.5f, false)));
                }
            }

            using (MovementTestWorld world = new MovementTestWorld())
            {
                world.PlaceBlocksInBox(new int3(2, GROUND, -2), new int3(2, GROUND + 3, 2), BlockType.Stone);

                using (ParallelPathfinder pathfinder = new ParallelPathfinder(world.Store, world.BlockTables, world.PathGraph))
                {
                    PathQuery local = FlightQuery(0.5f, GROUND + BAT_HOVER, 4.5f, true);
                    local.GoalFeet.y = GROUND + 1f;
                    Measure("flight local wall", pathfinder, One(local));
                }
            }
        }

        private void Measure(string scenario, ParallelPathfinder pathfinder, List<PathQuery> queries)
        {
            for (int run = 0; run < WARMUP_RUNS; run++)
                pathfinder.FindAll(queries);

            double[] times = new double[MEASURED_RUNS];
            int collectionsBefore = GC.CollectionCount(0);
            long usedBefore = Profiler.GetMonoUsedSizeLong();
            Stopwatch stopwatch = new Stopwatch();

            for (int run = 0; run < MEASURED_RUNS; run++)
            {
                stopwatch.Restart();
                pathfinder.FindAll(queries);
                stopwatch.Stop();
                times[run] = stopwatch.Elapsed.TotalMilliseconds;
            }

            long heapGrowth = Profiler.GetMonoUsedSizeLong() - usedBefore;
            int collections = GC.CollectionCount(0) - collectionsBefore;
            Array.Sort(times);
            double mean = 0d;

            foreach (double time in times)
                mean += time / MEASURED_RUNS;

            PathSearchSummary summary = pathfinder.SummaryAt(0);
            int waypoints = pathfinder.WaypointsAt(0).Length;
            _report.AppendLine(
                $"{scenario} | {times[MEASURED_RUNS / 2]:F3} | {mean:F3} | {summary.VisitedNodes} | {summary.ReachesGoal} | {summary.Failure} | {waypoints} | {heapGrowth} | {collections}"
            );
        }

        private static List<PathQuery> One(PathQuery query)
        {
            return new List<PathQuery> { query };
        }

        private static PathQuery GroundQuery(float startX, float startZ, float goalX, float goalZ)
        {
            PathAgent wolf = new PathAgent
            {
                Radius = WOLF_RADIUS,
                Height = WOLF_HEIGHT,
                StepBlocks = 1,
                FallBlocks = 3,
                Costs = new PathCosts { StepUp = 0.5f, FallPerBlock = 0.5f, Jump = 2f, ClimbPerBlock = 2f, Water = 6f, WaterEdge = 1f }
            };

            return PathQuery.Create(wolf, new float3(startX, GROUND, startZ), new float3(goalX, GROUND, goalZ), SEARCH_LIMIT);
        }

        private static PathQuery FlightQuery(float startX, float startY, float goalX, bool followsTarget)
        {
            PathAgent bat = new PathAgent { Radius = BAT_RADIUS, Height = BAT_HEIGHT, StepBlocks = 1, FallBlocks = 3 };
            float3 start = new float3(startX, startY, 0.5f);
            float3 goal = new float3(goalX, GROUND, 0.5f);
            PathQuery query = PathQuery.Create(bat, start, goal, SEARCH_LIMIT).WithFlightNavigation(BAT_HOVER, FlightNavigationSettings.Default, followsTarget);

            return followsTarget ? query.WithGoalAtEnemy() : query;
        }
    }
}
