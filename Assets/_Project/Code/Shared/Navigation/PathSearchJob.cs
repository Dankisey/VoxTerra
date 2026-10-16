using _Project.Code.Shared.World.Chunks;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Один поиск пути — задание Burst: выбирает способ передвижения и отдаёт поиск его правилам.</summary>
    /// <remarks>
    /// Каждое задание пишет только в свои контейнеры, а мир и чужой след только читает: задания одного
    /// тика идут параллельно, и порядок их выполнения на результат не влияет.
    /// </remarks>
    [BurstCompile(CompileSynchronously = true)]
    public struct PathSearchJob : IJob
    {
        [ReadOnly] public ChunkBlockReader Blocks;
        public PathQuery Query;

        [ReadOnly] public PathGraphView Graph;
        public bool UsesGraph;
        public PathCorridorSearch CorridorSearch;

        [ReadOnly] public NativeArray<int3> TrailCells;
        [ReadOnly] public NativeArray<PathMove> TrailMoves;
        [ReadOnly] public NativeHashMap<int3, int> TrailIndex;
        public PathSearchSummary TrailSummary;

        public NativeList<PathSearchNode> Nodes;
        public NativeHashMap<int3, int> NodeByCell;
        public NativeList<PathOpenEntry> OpenEntries;
        public NativeHashMap<int3, PathCellFact> Facts;
        public NativeHashMap<int3, int> FlightSurfaces;
        public NativeList<float3> FlightPoints;
        public NativeList<PathStep> Steps;

        public NativeList<int3> Cells;
        public NativeList<PathMove> Moves;
        public NativeList<int3> VisitedCells;
        public NativeList<PathWaypoint> Waypoints;
        public NativeReference<PathSearchSummary> Summary;

        public void Execute()
        {
            Nodes.Clear();
            NodeByCell.Clear();
            Facts.Clear();
            FlightSurfaces.Clear();
            FlightPoints.Clear();
            Cells.Clear();
            Moves.Clear();
            VisitedCells.Clear();
            Waypoints.Clear();

            PathSearchSummary summary = default(PathSearchSummary);
            PathSearchCore core = new PathSearchCore(Nodes, NodeByCell, OpenEntries, Steps, Cells, Moves, VisitedCells, Query);

            if (Query.FollowsFlightSurface)
                FindFlightPath(ref core, ref summary);
            else
                FindGroundPath(ref core, ref summary);

            Summary.Value = summary;
        }

        private void FindGroundPath(ref PathSearchCore core, ref PathSearchSummary summary)
        {
            PathTrail trail = new PathTrail
            {
                Cells = TrailCells,
                Moves = TrailMoves,
                Index = TrailIndex,
                Summary = TrailSummary
            };

            GroundPathSearch search = new GroundPathSearch(Blocks, Query, Facts, Graph, UsesGraph, CorridorSearch, trail, Waypoints);
            search.Run(ref core, ref summary);
        }

        private void FindFlightPath(ref PathSearchCore core, ref PathSearchSummary summary)
        {
            FlightSearchBudget budget = FlightSearchBudget.For(Query);
            budget.TrySpend();
            bool hasStartRoom = FlightStepRules.HasRoom(Blocks, Query.Agent, Query.StartFeet, 0f);

            if (hasStartRoom == false)
            {
                summary.Failure = PathFailure.StartNotStandable;

                return;
            }

            float flatDistance = math.distance(Query.StartFeet.xz, Query.GoalFeet.xz);
            bool isLocal = Query.FollowsLivingTarget && flatDistance <= Query.FlightNavigation.LocalRadius;

            if (isLocal)
            {
                LocalFlightSearch local = new LocalFlightSearch(Blocks, Query, FlightPoints, Waypoints, budget);
                local.Run(ref core, ref summary);

                return;
            }

            SurfaceFlightSearch surface = new SurfaceFlightSearch(Blocks, Query, FlightSurfaces, FlightPoints, Waypoints, budget);
            surface.Run(ref core, ref summary);
        }
    }
}
