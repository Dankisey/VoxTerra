using _Project.Code.Shared.World.Chunks;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{

    public struct GroundPathSearch : IPathSearchRules
    {
        private readonly ChunkBlockReader _blocks;
        private readonly PathQuery _query;
        private readonly PathGraphView _graph;
        private readonly bool _usesGraph;
        private readonly PathTrail _trail;
        private readonly NativeList<PathWaypoint> _waypoints;
        private PathCellFacts<ChunkBlockReader> _cells;
        private PathCorridorSearch _corridorSearch;

        public GroundPathSearch(
            ChunkBlockReader blocks,
            PathQuery query,
            NativeHashMap<int3, PathCellFact> facts,
            PathGraphView graph,
            bool usesGraph,
            PathCorridorSearch corridorSearch,
            PathTrail trail,
            NativeList<PathWaypoint> waypoints
        )
        {
            _blocks = blocks;
            _query = query;
            _graph = graph;
            _usesGraph = usesGraph;
            _corridorSearch = corridorSearch;
            _trail = trail;
            _waypoints = waypoints;
            _cells = new PathCellFacts<ChunkBlockReader>(blocks, query.Agent, facts);
        }

        public PathFailure FailureWhenNothingLeft => PathFailure.Unreachable;

        public void Run(ref PathSearchCore core, ref PathSearchSummary summary)
        {
            if (TryFindGroundNear(_query.StartFeet, PathGraphLimits.BODY_GROUND_DEPTH, out int3 start) == false)
            {
                summary.Failure = PathFailure.StartNotStandable;

                return;
            }

            int3 goal = TryFindGroundNear(_query.GoalFeet, PathGraphLimits.GOAL_GROUND_DEPTH, out int3 groundUnderGoal)
                ? groundUnderGoal
                : default(PathFootprint).CellOf(_query.GoalFeet, _query.Agent.Width);

            PathEstimate estimate = new PathEstimate { GuideCell = goal };

            if (_trail.Cells.Length > 0)
                estimate.GuideCell = NearestTrailCell(start);
            else if (_usesGraph)
                AskGraph(ref goal, ref estimate, ref summary);

            core.Search(ref this, start, PathMove.Walk, goal, estimate, ref summary);

            if (summary.GraphAnswer == PathGraphAnswer.NoRoute)
            {
                summary.ReachesGoal = false;
                summary.Failure = PathFailure.Unreachable;
            }

            default(PathSmoother).Smooth(_blocks, _query.Agent, core.Cells, core.Moves, _waypoints);
        }

        private bool CanTrustNoRoute()
        {
            return _query.Agent.Width <= default(PathGraphLimits).RegionBody().Width;
        }

        public bool TrySpendVisit()
        {
            return true;
        }

        public bool TryEndEarly(ref PathSearchCore core, int nodeIndex, ref PathSearchSummary summary)
        {
            int3 cell = core.Nodes[nodeIndex].Cell;

            if (_trail.Index.TryGetValue(cell, out int trailIndex) == false)
                return false;

            core.WritePath(nodeIndex);

            for (int index = trailIndex + 1; index < _trail.Cells.Length; index++)
            {
                core.Cells.Add(_trail.Cells[index]);
                core.Moves.Add(_trail.Moves[index]);
            }

            summary.ReachesGoal = _trail.Summary.ReachesGoal;
            summary.Failure = _trail.Summary.Failure;
            summary.JoinsTrail = true;

            return true;
        }

        public void FindSteps(int3 cell, NativeList<PathStep> steps)
        {
            default(PathStepRules).FindSteps(ref _cells, cell, steps);
        }

        public bool IsCloser(in PathSearchNode candidate, in PathSearchNode closest, in PathSearchSummary summary)
        {
            if (summary.GraphAnswer != PathGraphAnswer.NoRoute)
                return default(PathSearchCore).IsCloserByEstimate(candidate, closest);

            float3 candidateFeet = default(PathFootprint).FeetOf(candidate.Cell, _query.Agent.Width);
            float3 closestFeet = default(PathFootprint).FeetOf(closest.Cell, _query.Agent.Width);
            float candidateDistance = math.distancesq(candidateFeet, _query.GoalFeet);
            float closestDistance = math.distancesq(closestFeet, _query.GoalFeet);

            if (candidateDistance != closestDistance)
                return candidateDistance < closestDistance;

            return candidate.Cost < closest.Cost;
        }

        private void AskGraph(ref int3 goal, ref PathEstimate estimate, ref PathSearchSummary summary)
        {
            PathGraphAnswer answer = _corridorSearch.Find(
                ref _cells,
                _graph,
                _query.StartFeet,
                _query.GoalFeet,
                out float3 end,
                out float corridorLength,
                out int visitedRegions
            );

            if (answer == PathGraphAnswer.NoRoute && CanTrustNoRoute() == false)
                answer = PathGraphAnswer.Unknown;

            summary.GraphAnswer = answer;
            summary.VisitedRegions = visitedRegions;

            if (answer == PathGraphAnswer.NoRoute)
            {
                goal = TryFindGroundNear(end, PathGraphLimits.BODY_GROUND_DEPTH, out int3 groundAtEnd)
                    ? groundAtEnd
                    : default(PathFootprint).CellOf(end, _query.Agent.Width);
                estimate.GuideCell = goal;
            }

            bool hasCorridor = answer != PathGraphAnswer.Unknown && _corridorSearch.Corridor.Count > 0;

            if (hasCorridor == false)
                return;

            estimate.HasCorridor = true;
            estimate.Corridor = _corridorSearch;
            estimate.Blocks = _blocks;
            estimate.Graph = _graph;
            estimate.OffCorridorExtra = corridorLength;
        }

        private int3 NearestTrailCell(int3 start)
        {
            int3 nearest = _trail.Cells[0];
            float nearestDistance = math.distancesq(start, nearest);

            for (int index = 1; index < _trail.Cells.Length; index++)
            {
                float distance = math.distancesq(start, _trail.Cells[index]);

                if (distance >= nearestDistance)
                    continue;

                nearest = _trail.Cells[index];
                nearestDistance = distance;
            }

            return nearest;
        }

        private bool TryFindGroundNear(float3 feet, int depth, out int3 ground)
        {
            float3 surface = default(PathStepRules).SurfacePointFor(_cells.Blocks, _cells.Agent, feet);
            int3 cell = default(PathFootprint).CellOf(surface, _cells.Agent.Width);

            for (int below = 0; below <= depth; below++)
            {
                int3 level = cell - new int3(0, below, 0);

                if (TryFindStandableAround(level, out ground))
                    return true;
            }

            ground = cell;

            return false;
        }

        private bool TryFindStandableAround(int3 cell, out int3 standable)
        {
            standable = cell;

            if (_cells.IsStandable(cell))
                return true;

            for (int index = 0; index < PathStepRules.DIRECTION_COUNT; index++)
            {
                standable = cell + default(PathStepRules).DirectionAt(index);

                if (_cells.IsStandable(standable))
                    return true;
            }

            standable = cell;

            return false;
        }
    }

    public struct PathTrail
    {
        public NativeArray<int3> Cells;
        public NativeArray<PathMove> Moves;
        public NativeHashMap<int3, int> Index;
        public PathSearchSummary Summary;
    }
}
