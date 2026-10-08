using _Project.Code.Shared.World.Chunks;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Один поиск пути A* по клеткам вокселей — задание Burst.</summary>
    /// <remarks>
    /// Оценка остатка — расстояние по прямой: цена каждого хода не меньше его длины, поэтому найденный путь
    /// самый дешёвый. Предел клеток нужен для цели, до которой пути нет: без него поиск обошёл бы всю
    /// достижимую область. Не дойдя, поиск отдаёт путь к просмотренной клетке, ближайшей к цели.
    ///
    /// След вожака: если задан, поиск кончается на первой клетке чужого пути к той же цели, и дальше путь
    /// идёт по нему. Стая, бегущая в одну точку, считает один длинный путь и несколько коротких; путь
    /// последователя бывает чуть длиннее лучшего, и для зверей это даже естественнее.
    ///
    /// Перед подробным поиском спрашивается граф связности (<see cref="PathCorridorSearch"/>): он отвечает,
    /// есть ли путь, и даёт коридор, вдоль которого подробный поиск тянется даже на малом пределе клеток.
    ///
    /// Каждое задание пишет только в свои контейнеры, а мир и чужой след только читает: задания одного
    /// тика идут параллельно, и порядок их выполнения на результат не влияет.
    /// </remarks>
    [BurstCompile(CompileSynchronously = true)]
    public struct PathSearchJob : IJob
    {
        private const int NO_PARENT = -1;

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
        public NativeList<PathStep> Steps;

        public NativeList<int3> Cells;
        public NativeList<PathMove> Moves;
        public NativeList<int3> VisitedCells;
        public NativeList<PathWaypoint> Waypoints;
        public NativeReference<PathSearchSummary> Summary;

        private FlightSearchBudget _flightBudget;
        private bool _isLocalFlight;
        private bool _isLocalGoalLimited;
        private int3 _flightMinimum;
        private int3 _flightMaximum;
        private float3 _flightGoal;

        public void Execute()
        {
            Nodes.Clear();
            NodeByCell.Clear();
            Facts.Clear();
            FlightSurfaces.Clear();
            Cells.Clear();
            Moves.Clear();
            VisitedCells.Clear();
            Waypoints.Clear();

            PathSearchSummary summary = default(PathSearchSummary);

            if (Query.FollowsFlightSurface)
            {
                FindFlightPath(ref summary);
                Summary.Value = summary;

                return;
            }

            if (TryWriteFlightPath(ref summary))
            {
                Summary.Value = summary;

                return;
            }

            PathAgent agent = Query.Agent;
            PathCellFacts<ChunkBlockReader> cells = new PathCellFacts<ChunkBlockReader>(Blocks, agent, Facts);

            PathOpenList open = new PathOpenList(OpenEntries);

            if (TryFindGroundNear(ref cells, Query.StartFeet, PathGraphLimits.BODY_GROUND_DEPTH, out int3 start) == false)
            {
                summary.Failure = PathFailure.StartNotStandable;
                Summary.Value = summary;

                return;
            }

            int3 goal = TryFindGroundNear(ref cells, Query.GoalFeet, PathGraphLimits.GOAL_GROUND_DEPTH, out int3 groundUnderGoal)
                ? groundUnderGoal
                : PathFootprint.CellOf(Query.GoalFeet, agent.Width);

            PathEstimate estimate = new PathEstimate { GuideCell = goal };

            if (TrailCells.Length > 0)
                estimate.GuideCell = NearestTrailCell(start);
            else if (UsesGraph)
                AskGraph(ref cells, ref goal, ref estimate, ref summary);

            AddNode(ref open, start, NO_PARENT, 0f, PathMove.Walk, estimate);
            Search(ref cells, ref open, goal, estimate, ref summary);

            if (summary.GraphAnswer == PathGraphAnswer.NoRoute)
            {
                summary.ReachesGoal = false;
                summary.Failure = PathFailure.Unreachable;
            }

            PathSmoother.Smooth(Blocks, agent, Cells, Moves, Waypoints);
            Summary.Value = summary;
        }

        private void FindFlightPath(ref PathSearchSummary summary)
        {
            _flightBudget = new FlightSearchBudget { Limit = math.max(1, Query.MaxVisitedNodes) };
            _flightBudget.TrySpend();
            bool hasStartRoom = FlightStepRules.HasRoom(Blocks, Query.Agent, Query.StartFeet, 0f);

            if (hasStartRoom == false)
            {
                summary.Failure = PathFailure.StartNotStandable;

                return;
            }

            float flatDistance = math.distance(Query.StartFeet.xz, Query.GoalFeet.xz);
            _isLocalFlight = Query.FollowsLivingTarget && flatDistance <= Query.FlightNavigation.LocalRadius;
            int3 start;
            int3 goal;
            bool hasStart = _isLocalFlight
                ? PrepareLocalFlight(out start, out goal)
                : PrepareSurfaceFlight(out start, out goal);

            if (hasStart == false)
            {
                summary.Failure = _flightBudget.IsLimited ? PathFailure.NodeLimit : PathFailure.StartNotStandable;
                summary.VisitedNodes = _flightBudget.Used;

                return;
            }

            bool hasDirect = _isLocalFlight
                ? TryWriteDirectAirPath(ref summary)
                : TryWriteDirectSurfacePath(start, goal, ref summary);

            if (hasDirect == false)
            {
                Waypoints.Clear();
                PathOpenList open = new PathOpenList(OpenEntries);
                PathEstimate estimate = new PathEstimate { GuideCell = goal, HasFlightMoves = true, UsesAxisFlightMoves = _isLocalFlight };
                PathCellFacts<ChunkBlockReader> unusedGround = new PathCellFacts<ChunkBlockReader>(Blocks, Query.Agent, Facts);
                AddNode(ref open, start, NO_PARENT, 0f, PathMove.Fly, estimate);
                Search(ref unusedGround, ref open, goal, estimate, ref summary);
                bool keepsStartHeight = _isLocalFlight == false && CanKeepStartHeight();
                FlightPathWriter.Write(Query, Cells, Waypoints, _isLocalFlight, keepsStartHeight);

                if (_isLocalFlight && summary.ReachesGoal)
                    AppendLocalGoal(ref summary);
            }

            summary.VisitedNodes = _flightBudget.Used;
        }

        private bool PrepareLocalFlight(out int3 start, out int3 goal)
        {
            start = PathFootprint.CellOf(Query.StartFeet, Query.Agent.Width);
            int radius = (int)math.floor(Query.FlightNavigation.LocalRadius);
            _flightMinimum = start - radius;
            _flightMaximum = start + radius;
            float bodyLift = Query.IsGoalAtEnemy ? Query.FlightNavigation.GoalHeightOffset : 0f;
            float3 wanted = Query.GoalFeet + new float3(0f, bodyLift, 0f);
            _flightGoal = math.clamp(wanted, Query.StartFeet - radius, Query.StartFeet + radius);
            _isLocalGoalLimited = math.distancesq(wanted, _flightGoal) > math.EPSILON;
            float3 startGridFeet = PathFootprint.FeetOf(start, Query.Agent.Width);
            float3 gridGoal = _flightGoal - (Query.StartFeet - startGridFeet);
            goal = PathFootprint.CellOf(gridGoal, Query.Agent.Width);

            return true;
        }

        private bool PrepareSurfaceFlight(out int3 start, out int3 goal)
        {
            int3 startColumn = PathFootprint.CellOf(Query.StartFeet, Query.Agent.Width);
            int top = (int)math.floor(Query.StartFeet.y);
            bool hasSurface = FlightStepRules.TryFindReachableSurface(
                Blocks, Query, startColumn, top, Query.FlightNavigation.SurfaceSearchDepth,
                Query.StartFeet, 0f, FlightSurfaces, ref _flightBudget, out start, out float3 checkedEnd
            );
            goal = PathFootprint.CellOf(Query.GoalFeet, Query.Agent.Width);

            if (hasSurface == false)
            {
                if (_flightBudget.IsLimited)
                {
                    Waypoints.Add(new PathWaypoint { Feet = Query.StartFeet, Move = PathMove.Fly });
                    FlightPathWriter.AddLeg(checkedEnd, Waypoints);
                }

                return false;
            }

            int goalTop = (int)math.floor(Query.GoalFeet.y);
            bool hasGoal = FlightStepRules.TryFindSurface(
                Blocks, Query, goal, goalTop, Query.FlightNavigation.SurfaceSearchDepth,
                FlightSurfaces, ref _flightBudget, out int3 goalSurface
            );

            if (hasGoal)
                goal = goalSurface;

            return true;
        }

        private bool TryWriteDirectAirPath(ref PathSearchSummary summary)
        {
            if (_flightBudget.TrySpend() == false)
                return WriteLimitedAirStart(ref summary);

            float clearance = FlightStepRules.HasRoom(Blocks, Query.Agent, Query.StartFeet, Query.FlightNavigation.GroundClearance)
                ? Query.FlightNavigation.GroundClearance
                : 0f;

            if (_flightBudget.TrySpend() == false)
                return WriteLimitedAirStart(ref summary);

            bool hasGoalRoom = FlightStepRules.HasRoom(Blocks, Query.Agent, _flightGoal, Query.FlightNavigation.GroundClearance);

            if (hasGoalRoom == false)
                return false;

            bool reachesEnd = FlightStepRules.TryTravel(Blocks, Query.Agent, Query.StartFeet, _flightGoal, clearance, ref _flightBudget, out float3 end);

            if (reachesEnd == false && _flightBudget.IsLimited == false)
                return false;

            Waypoints.Add(new PathWaypoint { Feet = Query.StartFeet, Move = PathMove.Fly });
            FlightPathWriter.AddLeg(end, Waypoints);
            summary.ReachesGoal = reachesEnd && _isLocalGoalLimited == false;
            summary.Failure = summary.ReachesGoal ? PathFailure.None : PathFailure.NodeLimit;

            return true;
        }

        private bool WriteLimitedAirStart(ref PathSearchSummary summary)
        {
            Waypoints.Add(new PathWaypoint { Feet = Query.StartFeet, Move = PathMove.Fly });
            summary.Failure = PathFailure.NodeLimit;

            return true;
        }

        private bool TryWriteDirectSurfacePath(int3 start, int3 goal, ref PathSearchSummary summary)
        {
            Waypoints.Add(new PathWaypoint { Feet = Query.StartFeet, Move = PathMove.Fly });
            float3 from = StartColumnFeetOf(start);
            FlightPathWriter.AddLeg(from, Waypoints);
            float3 to = PathFootprint.FeetOf(goal, Query.Agent.Width);
            int checks = math.max(1, (int)math.ceil(math.distance(from.xz, to.xz)));
            int3 previous = start;

            for (int index = 1; index <= checks; index++)
            {
                float3 sample = math.lerp(from, to, (float)index / checks);
                int3 column = PathFootprint.CellOf(sample, Query.Agent.Width);
                int top = previous.y + Query.FlightNavigation.SurfaceRiseBlocks;
                int depth = Query.FlightNavigation.SurfaceRiseBlocks + Query.FlightNavigation.SurfaceDropBlocks;
                float3 last = Waypoints[Waypoints.Length - 1].Feet;
                bool hasSurface = FlightStepRules.TryFindReachableSurface(
                    Blocks, Query, column, top, depth, last, Query.FlightNavigation.GroundClearance,
                    FlightSurfaces, ref _flightBudget, out int3 surface, out float3 end
                );

                if (hasSurface == false)
                {
                    if (_flightBudget.IsLimited)
                        FlightPathWriter.AddLeg(end, Waypoints);

                    return FinishLimitedDirectFlight(ref summary);
                }

                FlightPathWriter.AddLeg(FlightStepRules.SurfaceFeetOf(surface, Query), Waypoints);
                previous = surface;
            }

            summary.ReachesGoal = true;

            return true;
        }

        /// <remarks>
        /// Летящее выше своей колонки тело не снижается до её высоты над опорой: новый путь посреди подъёма к уступу
        /// начинался со спуска, и мышь при частых поисках снова и снова теряла набранную высоту (отзыв 2026-10-07).
        /// Ход от старта до этой точки — горизонталь на высоте старта, её проверил поиск опоры старта.
        /// </remarks>
        private float3 StartColumnFeetOf(int3 start)
        {
            float3 feet = FlightStepRules.SurfaceFeetOf(start, Query);
            feet.y = math.max(feet.y, Query.StartFeet.y);

            return feet;
        }

        /// <summary>Можно ли обходному пути начаться на высоте старта: A* проверял соседей от высоты над опорой.</summary>
        private bool CanKeepStartHeight()
        {
            const int SECOND_CELL = 1;

            if (Cells.Length <= SECOND_CELL)
                return false;

            float3 startColumn = StartColumnFeetOf(Cells[0]);
            bool isAboveColumn = startColumn.y > FlightStepRules.SurfaceFeetOf(Cells[0], Query).y;

            if (isAboveColumn == false)
                return false;

            float3 next = FlightStepRules.SurfaceFeetOf(Cells[SECOND_CELL], Query);

            return FlightStepRules.CanTravel(Blocks, Query.Agent, startColumn, next, Query.FlightNavigation.GroundClearance, ref _flightBudget);
        }

        private bool FinishLimitedDirectFlight(ref PathSearchSummary summary)
        {
            if (_flightBudget.IsLimited == false)
                return false;

            summary.Failure = PathFailure.NodeLimit;

            return true;
        }

        private void AppendLocalGoal(ref PathSearchSummary summary)
        {
            float3 from = Waypoints[Waypoints.Length - 1].Feet;
            bool canReach = FlightStepRules.CanTravel(Blocks, Query.Agent, from, _flightGoal, Query.FlightNavigation.GroundClearance, ref _flightBudget);

            if (canReach)
                FlightPathWriter.AddLeg(_flightGoal, Waypoints);

            summary.ReachesGoal = canReach && _isLocalGoalLimited == false;
            summary.Failure = summary.ReachesGoal ? PathFailure.None : PathFailure.NodeLimit;
        }

        private bool TryWriteFlightPath(ref PathSearchSummary summary)
        {
            if (Query.IsFlying == false)
                return false;

            float lowerHeight = math.min(Query.StartFeet.y, Query.FlightHeight);
            float3 from = new float3(Query.StartFeet.x, lowerHeight, Query.StartFeet.z);
            float3 to = new float3(Query.GoalFeet.x, lowerHeight, Query.GoalFeet.z);
            PathAgent clearanceAgent = Query.Agent;
            clearanceAgent.Height += math.abs(Query.StartFeet.y - Query.FlightHeight);

            if (FlightPath.TryFindEnd(Blocks, clearanceAgent, from, to, Query.MaxVisitedNodes, out float3 checkedEnd) == false)
                return false;

            float3 end = new float3(checkedEnd.x, Query.FlightHeight, checkedEnd.z);
            Waypoints.Add(new PathWaypoint { Feet = Query.StartFeet, Move = PathMove.Walk });
            Waypoints.Add(new PathWaypoint { Feet = end, Move = PathMove.Walk });
            summary.ReachesGoal = math.all(checkedEnd.xz == to.xz);
            summary.Failure = summary.ReachesGoal ? PathFailure.None : PathFailure.NodeLimit;

            return true;
        }

        /// <remarks>
        /// Граф знает путь — подробный поиск идёт по коридору. Граф знает, что пути нет, — поиск ведёт
        /// к ближайшей достижимой области и не обходит всю округу. Граф не знает — поиск как без графа.
        /// </remarks>
        private void AskGraph(ref PathCellFacts<ChunkBlockReader> cells, ref int3 goal, ref PathEstimate estimate, ref PathSearchSummary summary)
        {
            PathGraphAnswer answer = CorridorSearch.Find(
                ref cells,
                Graph,
                Query.StartFeet,
                Query.GoalFeet,
                out float3 end,
                out float corridorLength,
                out int visitedRegions
            );

            summary.GraphAnswer = answer;
            summary.VisitedRegions = visitedRegions;

            if (answer == PathGraphAnswer.NoRoute)
            {
                goal = TryFindGroundNear(ref cells, end, PathGraphLimits.BODY_GROUND_DEPTH, out int3 groundAtEnd)
                    ? groundAtEnd
                    : PathFootprint.CellOf(end, Query.Agent.Width);
                estimate.GuideCell = goal;
            }

            bool hasCorridor = answer != PathGraphAnswer.Unknown && CorridorSearch.Corridor.Count > 0;

            if (hasCorridor == false)
                return;

            estimate.HasCorridor = true;
            estimate.Corridor = CorridorSearch;
            estimate.Blocks = Blocks;
            estimate.Graph = Graph;
            estimate.OffCorridorExtra = corridorLength;
        }

        private void Search(
            ref PathCellFacts<ChunkBlockReader> cells,
            ref PathOpenList open,
            int3 goal,
            PathEstimate estimate,
            ref PathSearchSummary summary
        )
        {
            int closest = 0;

            while (open.TryTake(out int nodeIndex, out float cost))
            {
                PathSearchNode node = Nodes[nodeIndex];
                bool isOutdated = node.IsVisited || cost > node.Cost;

                if (isOutdated)
                    continue;

                if (Query.FollowsFlightSurface && _flightBudget.TrySpend() == false)
                {
                    summary.Failure = PathFailure.NodeLimit;
                    WritePath(closest);

                    return;
                }

                node.IsVisited = true;
                Nodes[nodeIndex] = node;
                summary.VisitedNodes++;

                if (Query.RecordsVisitedCells)
                    VisitedCells.Add(node.Cell);

                bool isCloser = summary.GraphAnswer == PathGraphAnswer.NoRoute
                    ? IsCloserToOriginalGoal(node, Nodes[closest])
                    : IsCloserToGoal(node, Nodes[closest]);

                if (isCloser)
                    closest = nodeIndex;

                if (math.all(node.Cell == goal))
                {
                    summary.ReachesGoal = true;
                    WritePath(nodeIndex);

                    return;
                }

                if (Query.FollowsFlightSurface == false && TrailIndex.TryGetValue(node.Cell, out int trailIndex))
                {
                    WritePath(nodeIndex);
                    AppendTrailAfter(trailIndex);
                    summary.ReachesGoal = TrailSummary.ReachesGoal;
                    summary.Failure = TrailSummary.Failure;
                    summary.JoinsTrail = true;

                    return;
                }

                if (summary.VisitedNodes >= Query.MaxVisitedNodes)
                {
                    summary.Failure = PathFailure.NodeLimit;
                    WritePath(closest);

                    return;
                }

                if (Query.FollowsFlightSurface == false)
                    PathStepRules.FindSteps(ref cells, node.Cell, Steps);
                else if (_isLocalFlight)
                    FlightStepRules.FindAirSteps(Blocks, Query, node.Cell, _flightMinimum, _flightMaximum, Steps, ref _flightBudget);
                else
                    FlightStepRules.FindSurfaceSteps(Blocks, Query, node.Cell, FlightSurfaces, Steps, ref _flightBudget);

                for (int index = 0; index < Steps.Length; index++)
                {
                    PathStep step = Steps[index];
                    Offer(ref open, nodeIndex, node.Cost + step.Cost, step, estimate);
                }
            }

            summary.Failure = Query.FollowsFlightSurface && _flightBudget.IsLimited ? PathFailure.NodeLimit : PathFailure.Unreachable;
            WritePath(closest);
        }

        private void Offer(ref PathOpenList open, int parent, float cost, PathStep step, PathEstimate estimate)
        {
            if (NodeByCell.TryGetValue(step.To, out int known) == false)
            {
                AddNode(ref open, step.To, parent, cost, step.Move, estimate);

                return;
            }

            PathSearchNode node = Nodes[known];
            bool isCheaper = node.IsVisited == false && cost < node.Cost;

            if (isCheaper == false)
                return;

            node.Parent = parent;
            node.Cost = cost;
            node.Move = step.Move;
            Nodes[known] = node;
            open.Add(known, cost, node.Estimate);
        }

        private void AddNode(ref PathOpenList open, int3 cell, int parent, float cost, PathMove move, PathEstimate estimate)
        {
            PathSearchNode node = new PathSearchNode
            {
                Cell = cell,
                Parent = parent,
                Cost = cost,
                Estimate = estimate.Of(cell),
                Move = move
            };

            int index = Nodes.Length;
            Nodes.Add(node);
            NodeByCell.Add(cell, index);
            open.Add(index, cost, node.Estimate);
        }

        private void WritePath(int lastNode)
        {
            for (int index = lastNode; index != NO_PARENT; index = Nodes[index].Parent)
            {
                Cells.Add(Nodes[index].Cell);
                Moves.Add(Nodes[index].Move);
            }

            Reverse(Cells);
            Reverse(Moves);
        }

        /// <remarks>
        /// Последователь тянется к ближайшей клетке следа, а не к цели: курс на цель увёл бы его вдоль стены,
        /// которую след давно обошёл. Остановится он на любой клетке следа, какую встретит первой.
        /// </remarks>
        private int3 NearestTrailCell(int3 start)
        {
            int3 nearest = TrailCells[0];
            float nearestDistance = math.distancesq(start, nearest);

            for (int index = 1; index < TrailCells.Length; index++)
            {
                float distance = math.distancesq(start, TrailCells[index]);

                if (distance >= nearestDistance)
                    continue;

                nearest = TrailCells[index];
                nearestDistance = distance;
            }

            return nearest;
        }

        private void AppendTrailAfter(int trailIndex)
        {
            for (int index = trailIndex + 1; index < TrailCells.Length; index++)
            {
                Cells.Add(TrailCells[index]);
                Moves.Add(TrailMoves[index]);
            }
        }

        /// <remarks>
        /// Тело в прыжке или полёте висит над землёй, а стоящее у края — наполовину над пустотой, и его
        /// собственная клетка без опоры. Поэтому сначала клетка под ступнями и соседние, затем ниже.
        /// </remarks>
        /// <param name="depth">Насколько ниже искать землю: у тела — несколько блоков, у цели в воздухе — глубже.</param>
        private static bool TryFindGroundNear(ref PathCellFacts<ChunkBlockReader> cells, float3 feet, int depth, out int3 ground)
        {
            float3 surface = PathStepRules.SurfacePointFor(cells.Blocks, cells.Agent, feet);
            int3 cell = PathFootprint.CellOf(surface, cells.Agent.Width);

            for (int below = 0; below <= depth; below++)
            {
                int3 level = cell - new int3(0, below, 0);

                if (TryFindStandableAround(ref cells, level, out ground))
                    return true;
            }

            ground = cell;

            return false;
        }

        private static bool TryFindStandableAround(ref PathCellFacts<ChunkBlockReader> cells, int3 cell, out int3 standable)
        {
            standable = cell;

            if (cells.IsStandable(cell))
                return true;

            for (int index = 0; index < PathStepRules.DIRECTION_COUNT; index++)
            {
                standable = cell + PathStepRules.DirectionAt(index);

                if (cells.IsStandable(standable))
                    return true;
            }

            standable = cell;

            return false;
        }

        /// <remarks>Ближе к цели — меньше остаток; при равном остатке дешевле дорога до клетки.</remarks>
        private static bool IsCloserToGoal(PathSearchNode candidate, PathSearchNode closest)
        {
            if (candidate.Estimate != closest.Estimate)
                return candidate.Estimate < closest.Estimate;

            return candidate.Cost < closest.Cost;
        }

        /// <remarks>Эталонная область может быть связна через щель, в которую тело не помещается: частичный путь выбирает только реально посещённую клетку.</remarks>
        private bool IsCloserToOriginalGoal(PathSearchNode candidate, PathSearchNode closest)
        {
            float3 candidateFeet = PathFootprint.FeetOf(candidate.Cell, Query.Agent.Width);
            float3 closestFeet = PathFootprint.FeetOf(closest.Cell, Query.Agent.Width);
            float candidateDistance = math.distancesq(candidateFeet, Query.GoalFeet);
            float closestDistance = math.distancesq(closestFeet, Query.GoalFeet);

            if (candidateDistance != closestDistance)
                return candidateDistance < closestDistance;

            return candidate.Cost < closest.Cost;
        }

        private static void Reverse<T>(NativeList<T> list) where T : unmanaged
        {
            for (int left = 0, right = list.Length - 1; left < right; left++, right--)
            {
                T kept = list[left];
                list[left] = list[right];
                list[right] = kept;
            }
        }
    }

    /// <summary>Просмотренная или ждущая клетка поиска: откуда пришли, почём и как.</summary>
    public struct PathSearchNode
    {
        public int3 Cell;
        public int Parent;
        public float Cost;
        public float Estimate;
        public PathMove Move;
        public bool IsVisited;
    }
}
