using System;
using _Project.Code.Shared.World.Chunks;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Нативная память одного поиска: рабочие списки и итог.</summary>
    /// <remarks>
    /// Выделяется один раз на сессию, а не на каждый поиск, — иначе выделение на горячем пути.
    /// Параллельные поиски одного тика берут разные слоты.
    /// </remarks>
    public sealed class PathSearchSlot : IDisposable
    {
        private const int INITIAL_NODE_CAPACITY = 1024;
        private const int INITIAL_STEP_CAPACITY = 16;
        private const int INITIAL_PATH_CAPACITY = 64;

        private NativeList<PathSearchNode> _nodes = new NativeList<PathSearchNode>(INITIAL_NODE_CAPACITY, Allocator.Persistent);
        private NativeHashMap<int3, int> _nodeByCell = new NativeHashMap<int3, int>(INITIAL_NODE_CAPACITY, Allocator.Persistent);
        private NativeList<PathOpenEntry> _openEntries = new NativeList<PathOpenEntry>(INITIAL_NODE_CAPACITY, Allocator.Persistent);
        private NativeHashMap<int3, PathCellFact> _facts = new NativeHashMap<int3, PathCellFact>(INITIAL_NODE_CAPACITY, Allocator.Persistent);
        private NativeHashMap<int3, int> _flightSurfaces = new NativeHashMap<int3, int>(INITIAL_NODE_CAPACITY, Allocator.Persistent);
        private NativeList<float3> _flightPoints = new NativeList<float3>(INITIAL_PATH_CAPACITY, Allocator.Persistent);
        private NativeList<PathStep> _steps = new NativeList<PathStep>(INITIAL_STEP_CAPACITY, Allocator.Persistent);
        private NativeList<int3> _cells = new NativeList<int3>(INITIAL_PATH_CAPACITY, Allocator.Persistent);
        private NativeList<PathMove> _moves = new NativeList<PathMove>(INITIAL_PATH_CAPACITY, Allocator.Persistent);
        private NativeList<int3> _visitedCells = new NativeList<int3>(0, Allocator.Persistent);
        private NativeList<PathWaypoint> _waypoints = new NativeList<PathWaypoint>(INITIAL_PATH_CAPACITY, Allocator.Persistent);
        private NativeReference<PathSearchSummary> _summary = new NativeReference<PathSearchSummary>(Allocator.Persistent);
        private NativeHashMap<int3, int> _trailIndex = new NativeHashMap<int3, int>(INITIAL_PATH_CAPACITY, Allocator.Persistent);
        private NativeHashMap<int3, int> _noTrailIndex = new NativeHashMap<int3, int>(0, Allocator.Persistent);
        private NativeArray<int3> _noTrailCells = new NativeArray<int3>(0, Allocator.Persistent);
        private NativeArray<PathMove> _noTrailMoves = new NativeArray<PathMove>(0, Allocator.Persistent);
        private NativeHashMap<int3, PathCellFact> _regionFacts = new NativeHashMap<int3, PathCellFact>(INITIAL_NODE_CAPACITY, Allocator.Persistent);
        private NativeArray<int> _regionParents = new NativeArray<int>(PathGraphLimits.PIECE_VOLUME, Allocator.Persistent);
        private NativeList<PathStep> _regionSteps = new NativeList<PathStep>(INITIAL_STEP_CAPACITY, Allocator.Persistent);
        private NativeHashSet<int3> _labeledPieces = new NativeHashSet<int3>(INITIAL_PATH_CAPACITY, Allocator.Persistent);
        private NativeHashMap<int3, int3> _keyByCell = new NativeHashMap<int3, int3>(INITIAL_NODE_CAPACITY, Allocator.Persistent);
        private NativeHashMap<int3, float4> _sums = new NativeHashMap<int3, float4>(INITIAL_PATH_CAPACITY, Allocator.Persistent);
        private NativeList<PathCorridorNode> _corridorNodes = new NativeList<PathCorridorNode>(INITIAL_NODE_CAPACITY, Allocator.Persistent);
        private NativeHashMap<int3, int> _corridorNodeByRegion = new NativeHashMap<int3, int>(INITIAL_NODE_CAPACITY, Allocator.Persistent);
        private NativeList<PathOpenEntry> _corridorOpen = new NativeList<PathOpenEntry>(INITIAL_NODE_CAPACITY, Allocator.Persistent);
        private NativeList<int> _route = new NativeList<int>(INITIAL_PATH_CAPACITY, Allocator.Persistent);
        private NativeHashMap<int3, float4> _corridor = new NativeHashMap<int3, float4>(INITIAL_PATH_CAPACITY, Allocator.Persistent);

        public PathSearchSummary Summary => _summary.Value;

        /// <summary>Поиск сам по себе, без чужого следа; сначала спрашивает граф связности.</summary>
        public PathSearchJob CreateJob(ChunkBlockReader blocks, PathGraphView graph, PathQuery query)
        {
            PathSearchJob job = CreateBareJob(blocks, graph, query);
            job.UsesGraph = true;
            job.TrailCells = _noTrailCells;
            job.TrailMoves = _noTrailMoves;
            job.TrailIndex = _noTrailIndex;

            return job;
        }

        /// <summary>Поиск, который кончается на следе вожака. След вожака должен быть уже записан <see cref="IndexTrail"/>.</summary>
        public PathSearchJob CreateJobFollowing(ChunkBlockReader blocks, PathGraphView graph, PathQuery query, PathSearchSlot leader)
        {
            PathSearchJob job = CreateBareJob(blocks, graph, query);
            job.TrailCells = leader._cells.AsArray();
            job.TrailMoves = leader._moves.AsArray();
            job.TrailIndex = leader._trailIndex;
            job.TrailSummary = leader.Summary;

            return job;
        }

        /// <summary>Готовит найденный путь служить следом: клетка → её номер в пути.</summary>
        public void IndexTrail()
        {
            _trailIndex.Clear();

            for (int index = 0; index < _cells.Length; index++)
                _trailIndex.TryAdd(_cells[index], index);
        }

        public PathWaypoint[] WaypointsToArray()
        {
            return _waypoints.AsArray().ToArray();
        }

        public void CopyTo(PathSearchResult result)
        {
            result.Clear();
            PathSearchSummary summary = Summary;
            result.ReachesGoal = summary.ReachesGoal;
            result.Failure = summary.Failure;
            result.VisitedNodes = summary.VisitedNodes;
            result.JoinsTrail = summary.JoinsTrail;
            result.GraphAnswer = summary.GraphAnswer;
            result.VisitedRegions = summary.VisitedRegions;

            for (int index = 0; index < _cells.Length; index++)
            {
                result.Cells.Add(_cells[index]);
                result.Moves.Add(_moves[index]);
            }

            for (int index = 0; index < _visitedCells.Length; index++)
                result.VisitedCells.Add(_visitedCells[index]);

            for (int index = 0; index < _waypoints.Length; index++)
                result.Waypoints.Add(_waypoints[index]);
        }

        public void Dispose()
        {
            _nodes.Dispose();
            _nodeByCell.Dispose();
            _openEntries.Dispose();
            _facts.Dispose();
            _flightSurfaces.Dispose();
            _flightPoints.Dispose();
            _steps.Dispose();
            _cells.Dispose();
            _moves.Dispose();
            _visitedCells.Dispose();
            _waypoints.Dispose();
            _summary.Dispose();
            _trailIndex.Dispose();
            _noTrailIndex.Dispose();
            _noTrailCells.Dispose();
            _noTrailMoves.Dispose();
            _regionFacts.Dispose();
            _regionParents.Dispose();
            _regionSteps.Dispose();
            _labeledPieces.Dispose();
            _keyByCell.Dispose();
            _sums.Dispose();
            _corridorNodes.Dispose();
            _corridorNodeByRegion.Dispose();
            _corridorOpen.Dispose();
            _route.Dispose();
            _corridor.Dispose();
        }

        private PathSearchJob CreateBareJob(ChunkBlockReader blocks, PathGraphView graph, PathQuery query)
        {
            return new PathSearchJob
            {
                Blocks = blocks,
                Query = query,
                Graph = graph,
                CorridorSearch = new PathCorridorSearch
                {
                    RegionFacts = _regionFacts,
                    RegionParents = _regionParents,
                    RegionSteps = _regionSteps,
                    LabeledPieces = _labeledPieces,
                    KeyByCell = _keyByCell,
                    Sums = _sums,
                    Nodes = _corridorNodes,
                    NodeByRegion = _corridorNodeByRegion,
                    OpenEntries = _corridorOpen,
                    Route = _route,
                    Corridor = _corridor
                },
                Nodes = _nodes,
                NodeByCell = _nodeByCell,
                OpenEntries = _openEntries,
                Facts = _facts,
                FlightSurfaces = _flightSurfaces,
                FlightPoints = _flightPoints,
                Steps = _steps,
                Cells = _cells,
                Moves = _moves,
                VisitedCells = _visitedCells,
                Waypoints = _waypoints,
                Summary = _summary
            };
        }
    }
}
