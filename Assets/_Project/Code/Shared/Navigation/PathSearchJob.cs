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
            Cells.Clear();
            Moves.Clear();
            VisitedCells.Clear();
            Waypoints.Clear();

            PathSearchSummary summary = default(PathSearchSummary);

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
                Blocks,
                Graph,
                Query.Agent,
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

                node.IsVisited = true;
                Nodes[nodeIndex] = node;
                summary.VisitedNodes++;

                if (Query.RecordsVisitedCells)
                    VisitedCells.Add(node.Cell);

                if (IsCloserToGoal(node, Nodes[closest]))
                    closest = nodeIndex;

                if (math.all(node.Cell == goal))
                {
                    summary.ReachesGoal = true;
                    WritePath(nodeIndex);

                    return;
                }

                if (TrailIndex.TryGetValue(node.Cell, out int trailIndex))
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

                PathStepRules.FindSteps(ref cells, node.Cell, Steps);

                for (int index = 0; index < Steps.Length; index++)
                {
                    PathStep step = Steps[index];
                    Offer(ref open, nodeIndex, node.Cost + step.Cost, step, estimate);
                }
            }

            summary.Failure = PathFailure.Unreachable;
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
            int3 cell = PathFootprint.CellOf(feet, cells.Agent.Width);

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
