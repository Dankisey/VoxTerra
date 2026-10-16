using _Project.Code.Shared.World.Chunks;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Ближний полёт к живому врагу: куб вокруг старта, прямой ход или обход A* по шести осям.</summary>
    /// <remarks>Сетка привязана к фактическим ступням старта, а не к середине его клетки.</remarks>
    public struct LocalFlightSearch : IPathSearchRules
    {
        private readonly ChunkBlockReader _blocks;
        private readonly PathQuery _query;
        private readonly NativeList<float3> _points;
        private readonly NativeList<PathWaypoint> _waypoints;
        private FlightSearchBudget _budget;
        private int3 _minimum;
        private int3 _maximum;
        private float3 _goal;
        private bool _isGoalClipped;
        private float _startClearance;

        public LocalFlightSearch(
            ChunkBlockReader blocks,
            PathQuery query,
            NativeList<float3> points,
            NativeList<PathWaypoint> waypoints,
            FlightSearchBudget budget
        )
        {
            _blocks = blocks;
            _query = query;
            _points = points;
            _waypoints = waypoints;
            _budget = budget;
            _minimum = default;
            _maximum = default;
            _goal = default;
            _isGoalClipped = false;
            _startClearance = 0f;
        }

        public PathFailure FailureWhenNothingLeft => _budget.IsLimited ? PathFailure.NodeLimit : PathFailure.Unreachable;

        public void Run(ref PathSearchCore core, ref PathSearchSummary summary)
        {
            int3 start = Prepare();

            if (TryPlanDirectPath(ref summary) == false)
            {
                _points.Clear();
                PathEstimate estimate = new PathEstimate { GuideCell = GoalCell(start), HasFlightMoves = true, UsesAxisFlightMoves = true };
                core.Search(ref this, start, PathMove.Fly, estimate.GuideCell, estimate, ref summary);
                PlanSearchedPath(core.Cells, ref summary);
            }

            WritePoints();
            summary.VisitedNodes = _budget.Used;
        }

        public bool TrySpendVisit()
        {
            return _budget.TrySpend();
        }

        public bool TryEndEarly(ref PathSearchCore core, int nodeIndex, ref PathSearchSummary summary)
        {
            return false;
        }

        public void FindSteps(int3 cell, NativeList<PathStep> steps)
        {
            FlightStepRules.FindAirSteps(_blocks, _query, cell, _minimum, _maximum, steps, ref _budget);
        }

        public bool IsCloser(in PathSearchNode candidate, in PathSearchNode closest, in PathSearchSummary summary)
        {
            return PathSearchCore.IsCloserByEstimate(candidate, closest);
        }

        private int3 Prepare()
        {
            int3 start = PathFootprint.CellOf(_query.StartFeet, _query.Agent.Width);
            int radius = (int)math.floor(_query.FlightNavigation.LocalRadius);
            _minimum = start - radius;
            _maximum = start + radius;
            float bodyLift = _query.IsGoalAtEnemy ? _query.FlightNavigation.GoalHeightOffset : 0f;
            float3 wanted = _query.GoalFeet + new float3(0f, bodyLift, 0f);
            _goal = math.clamp(wanted, _query.StartFeet - radius, _query.StartFeet + radius);
            _isGoalClipped = math.distancesq(wanted, _goal) > math.EPSILON;

            return start;
        }

        private int3 GoalCell(int3 start)
        {
            float3 startGridFeet = PathFootprint.FeetOf(start, _query.Agent.Width);
            float3 gridGoal = _goal - (_query.StartFeet - startGridFeet);

            return PathFootprint.CellOf(gridGoal, _query.Agent.Width);
        }

        /// <summary>Прямо от старта к цели: прямая, а если она закрыта — ломаная через высоту выше обоих концов.</summary>
        private bool TryPlanDirectPath(ref PathSearchSummary summary)
        {
            _points.Add(_query.StartFeet);

            if (_budget.TrySpend() == false)
                return PlanLimitedStart(ref summary);

            bool hasStartRoom = FlightStepRules.HasRoom(_blocks, _query.Agent, _query.StartFeet, _query.FlightNavigation.GroundClearance);
            _startClearance = hasStartRoom ? _query.FlightNavigation.GroundClearance : 0f;

            if (_budget.TrySpend() == false)
                return PlanLimitedStart(ref summary);

            bool hasGoalRoom = FlightStepRules.HasRoom(_blocks, _query.Agent, _goal, _query.FlightNavigation.GroundClearance);

            if (hasGoalRoom == false)
                return false;

            bool isStraight = FlightStepRules.TryTravelStraight(_blocks, _query.Agent, _query.StartFeet, _goal, _startClearance, ref _budget, out float3 end);
            bool reachesEnd = isStraight;

            if (isStraight == false && _budget.IsLimited == false)
                reachesEnd = FlightStepRules.TryTravel(_blocks, _query.Agent, _query.StartFeet, _goal, _startClearance, ref _budget, out end);

            if (reachesEnd == false && _budget.IsLimited == false)
                return false;

            _points.Add(end);
            summary.ReachesGoal = reachesEnd && _isGoalClipped == false;
            summary.Failure = summary.ReachesGoal ? PathFailure.None : PathFailure.NodeLimit;

            return true;
        }

        private bool PlanLimitedStart(ref PathSearchSummary summary)
        {
            summary.Failure = PathFailure.NodeLimit;

            return true;
        }

        private void PlanSearchedPath(NativeList<int3> cells, ref PathSearchSummary summary)
        {
            _points.Add(_query.StartFeet);

            for (int index = 0; index < cells.Length; index++)
                _points.Add(FlightStepRules.AirFeetOf(cells[index], _query));

            if (summary.ReachesGoal == false)
                return;

            float3 from = _points[_points.Length - 1];
            float clearance = _query.FlightNavigation.GroundClearance;
            bool canReach = FlightStepRules.TryTravelStraight(_blocks, _query.Agent, from, _goal, clearance, ref _budget, out _)
                || FlightStepRules.CanTravel(_blocks, _query.Agent, from, _goal, clearance, ref _budget);

            if (canReach)
                _points.Add(_goal);

            summary.ReachesGoal = canReach && _isGoalClipped == false;
            summary.Failure = summary.ReachesGoal ? PathFailure.None : PathFailure.NodeLimit;
        }

        private void WritePoints()
        {
            FlightPathPlan plan = new FlightPathPlan
            {
                Points = _points,
                Agent = _query.Agent,
                Clearance = _query.FlightNavigation.GroundClearance,
                StartClearance = _startClearance,
                KeepsAboveFloor = false
            };

            FlightSearchBudget straightBudget = FlightSearchBudget.For(_query);
            FlightPathWriter.Write(_blocks, plan, ref straightBudget, _waypoints);
        }
    }
}
