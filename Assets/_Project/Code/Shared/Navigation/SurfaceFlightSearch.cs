using _Project.Code.Shared.World.Chunks;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Дальний полёт над поверхностью: колонки на высоте опора + зависание, прямой коридор или обход A* по восьми соседям.</summary>
    public struct SurfaceFlightSearch : IPathSearchRules
    {
        private const int SECOND_CELL = 1;

        private readonly ChunkBlockReader _blocks;
        private readonly PathQuery _query;
        private readonly NativeHashMap<int3, int> _surfaces;
        private readonly NativeList<float3> _points;
        private readonly NativeList<PathWaypoint> _waypoints;
        private FlightSearchBudget _budget;

        public SurfaceFlightSearch(
            ChunkBlockReader blocks,
            PathQuery query,
            NativeHashMap<int3, int> surfaces,
            NativeList<float3> points,
            NativeList<PathWaypoint> waypoints,
            FlightSearchBudget budget
        )
        {
            _blocks = blocks;
            _query = query;
            _surfaces = surfaces;
            _points = points;
            _waypoints = waypoints;
            _budget = budget;
        }

        public PathFailure FailureWhenNothingLeft => _budget.IsLimited ? PathFailure.NodeLimit : PathFailure.Unreachable;

        public void Run(ref PathSearchCore core, ref PathSearchSummary summary)
        {
            if (TryPrepare(out int3 start, out int3 goal) == false)
            {
                summary.Failure = _budget.IsLimited ? PathFailure.NodeLimit : PathFailure.StartNotStandable;
                WritePoints();
                summary.VisitedNodes = _budget.Used;

                return;
            }

            if (TryPlanDirectPath(start, goal, ref summary) == false)
            {
                PathEstimate estimate = new PathEstimate { GuideCell = goal, HasFlightMoves = true };
                core.Search(ref this, start, PathMove.Fly, goal, estimate, ref summary);
                PlanSearchedPath(core.Cells);
            }

            if (summary.ReachesGoal && _query.FollowsLivingTarget)
                AddLivingGoalHeight();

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
            FlightStepRules.FindSurfaceSteps(_blocks, _query, cell, _surfaces, steps, ref _budget);
        }

        public bool IsCloser(in PathSearchNode candidate, in PathSearchNode closest, in PathSearchSummary summary)
        {
            return PathSearchCore.IsCloserByEstimate(candidate, closest);
        }

        private bool TryPrepare(out int3 start, out int3 goal)
        {
            int3 startColumn = PathFootprint.CellOf(_query.StartFeet, _query.Agent.Width);
            int top = (int)math.floor(_query.StartFeet.y);
            bool hasSurface = FlightStepRules.TryFindReachableSurface(
                _blocks, _query, startColumn, top, _query.FlightNavigation.SurfaceSearchDepth,
                _query.StartFeet, 0f, _surfaces, ref _budget, out start, out float3 checkedEnd
            );
            goal = PathFootprint.CellOf(_query.GoalFeet, _query.Agent.Width);

            if (hasSurface == false)
            {
                if (_budget.IsLimited)
                {
                    _points.Add(_query.StartFeet);
                    _points.Add(checkedEnd);
                }

                return false;
            }

            int goalTop = (int)math.floor(_query.GoalFeet.y);
            bool hasGoal = FlightStepRules.TryFindSurface(
                _blocks, _query, goal, goalTop, _query.FlightNavigation.SurfaceSearchDepth,
                _surfaces, ref _budget, out int3 goalSurface
            );

            if (hasGoal)
                goal = goalSurface;

            return true;
        }

        /// <summary>Прямой коридор: колонка на каждый метр, каждая проверена ходом от предыдущей.</summary>
        private bool TryPlanDirectPath(int3 start, int3 goal, ref PathSearchSummary summary)
        {
            _points.Add(_query.StartFeet);
            float3 from = StartColumnFeetOf(start);
            _points.Add(from);
            float3 to = PathFootprint.FeetOf(goal, _query.Agent.Width);
            int checks = math.max(1, (int)math.ceil(math.distance(from.xz, to.xz)));
            int3 previous = start;

            for (int index = 1; index <= checks; index++)
            {
                float3 sample = math.lerp(from, to, (float)index / checks);
                int3 column = PathFootprint.CellOf(sample, _query.Agent.Width);
                int top = previous.y + _query.FlightNavigation.SurfaceRiseBlocks;
                int depth = _query.FlightNavigation.SurfaceRiseBlocks + _query.FlightNavigation.SurfaceDropBlocks;
                float3 last = _points[_points.Length - 1];
                bool hasSurface = FlightStepRules.TryFindReachableSurface(
                    _blocks, _query, column, top, depth, last, _query.FlightNavigation.GroundClearance,
                    _surfaces, ref _budget, out int3 surface, out float3 end
                );

                if (hasSurface == false)
                {
                    if (_budget.IsLimited == false)
                    {
                        _points.Clear();

                        return false;
                    }

                    _points.Add(end);
                    summary.Failure = PathFailure.NodeLimit;

                    return true;
                }

                _points.Add(FlightStepRules.SurfaceFeetOf(surface, _query));
                previous = surface;
            }

            summary.ReachesGoal = true;

            return true;
        }

        private void PlanSearchedPath(NativeList<int3> cells)
        {
            bool keepsStartHeight = CanKeepStartHeight(cells);
            _points.Add(_query.StartFeet);

            for (int index = 0; index < cells.Length; index++)
            {
                float3 feet = FlightStepRules.SurfaceFeetOf(cells[index], _query);
                bool isStartColumn = index == 0;

                if (keepsStartHeight && isStartColumn)
                    feet.y = math.max(feet.y, _query.StartFeet.y);

                _points.Add(feet);
            }
        }

        /// <remarks>
        /// Летящее выше своей колонки тело не снижается до её высоты над опорой. Ход от старта до этой точки —
        /// горизонталь на высоте старта, её уже проверил поиск опоры старта.
        /// </remarks>
        private float3 StartColumnFeetOf(int3 start)
        {
            float3 feet = FlightStepRules.SurfaceFeetOf(start, _query);
            feet.y = math.max(feet.y, _query.StartFeet.y);

            return feet;
        }

        /// <summary>Можно ли обходному пути начаться на высоте старта: A* проверял соседей от высоты над опорой.</summary>
        private bool CanKeepStartHeight(NativeList<int3> cells)
        {
            if (cells.Length <= SECOND_CELL)
                return false;

            float3 startColumn = StartColumnFeetOf(cells[0]);
            bool isAboveColumn = startColumn.y > FlightStepRules.SurfaceFeetOf(cells[0], _query).y;

            if (isAboveColumn == false)
                return false;

            float3 next = FlightStepRules.SurfaceFeetOf(cells[SECOND_CELL], _query);

            return FlightStepRules.CanTravel(_blocks, _query.Agent, startColumn, next, _query.FlightNavigation.GroundClearance, ref _budget);
        }

        /// <remarks>
        /// Путь над поверхностью кончается на высоте зависания над опорой под целью, а живой враг бывает выше:
        /// в прыжке, на планере. Прямая к опоре под ним увела бы летуна к земле, и у врага он поднимался бы снова.
        /// </remarks>
        private void AddLivingGoalHeight()
        {
            float bodyLift = _query.IsGoalAtEnemy ? _query.FlightNavigation.GoalHeightOffset : 0f;
            float3 wanted = _query.GoalFeet + new float3(0f, bodyLift, 0f);
            float3 last = _points[_points.Length - 1];
            float clearance = _query.FlightNavigation.GroundClearance;

            if (wanted.y <= last.y || _budget.TrySpend() == false)
                return;

            if (FlightStepRules.HasRoom(_blocks, _query.Agent, wanted, clearance) == false)
                return;

            bool canReach = FlightStepRules.TryTravelStraight(_blocks, _query.Agent, last, wanted, clearance, ref _budget, out _)
                || FlightStepRules.CanTravel(_blocks, _query.Agent, last, wanted, clearance, ref _budget);

            if (canReach)
                _points.Add(wanted);
        }

        private void WritePoints()
        {
            FlightPathPlan plan = new FlightPathPlan
            {
                Points = _points,
                Agent = _query.Agent,
                Clearance = _query.FlightNavigation.GroundClearance,
                StartClearance = 0f,
                KeepsAboveFloor = true
            };

            FlightSearchBudget straightBudget = FlightSearchBudget.For(_query);
            FlightPathWriter.Write(_blocks, plan, ref straightBudget, _waypoints);
        }
    }
}
