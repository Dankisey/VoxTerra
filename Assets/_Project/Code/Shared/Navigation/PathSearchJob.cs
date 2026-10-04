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
    /// Каждое задание пишет только в свои контейнеры, а мир и чужой след только читает: задания одного
    /// тика идут параллельно, и порядок их выполнения на результат не влияет.
    /// </remarks>
    [BurstCompile(CompileSynchronously = true)]
    public struct PathSearchJob : IJob
    {
        /// <summary>Насколько ниже висящего в воздухе тела искать землю под ним, в блоках.</summary>
        private const int GROUND_SEARCH_DEPTH = 8;

        private const int NO_PARENT = -1;

        [ReadOnly] public ChunkBlockReader Blocks;
        public PathQuery Query;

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
            PathAgent agent = Query.Agent;
            PathCellFacts<ChunkBlockReader> cells = new PathCellFacts<ChunkBlockReader>(Blocks, agent, Facts);
            PathOpenList open = new PathOpenList(OpenEntries);

            if (TryFindGroundNear(ref cells, Query.StartFeet, out int3 start) == false)
            {
                summary.Failure = PathFailure.StartNotStandable;
                Summary.Value = summary;

                return;
            }

            int3 goal = TryFindGroundNear(ref cells, Query.GoalFeet, out int3 groundUnderGoal)
                ? groundUnderGoal
                : PathFootprint.CellOf(Query.GoalFeet, agent.Width);

            int3 guideCell = TrailCells.Length > 0 ? NearestTrailCell(start) : goal;
            AddNode(ref open, start, NO_PARENT, 0f, PathMove.Walk, guideCell);
            Search(ref cells, ref open, goal, guideCell, ref summary);
            PathSmoother.Smooth(Blocks, agent, Cells, Moves, Waypoints);
            Summary.Value = summary;
        }

        /// <param name="guideCell">К какой клетке тянет оценка остатка: к цели, а у последователя — к ближайшей клетке следа.</param>
        private void Search(
            ref PathCellFacts<ChunkBlockReader> cells,
            ref PathOpenList open,
            int3 goal,
            int3 guideCell,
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
                    Offer(ref open, nodeIndex, node.Cost + step.Cost, step, guideCell);
                }
            }

            summary.Failure = PathFailure.Unreachable;
            WritePath(closest);
        }

        private void Offer(ref PathOpenList open, int parent, float cost, PathStep step, int3 guideCell)
        {
            if (NodeByCell.TryGetValue(step.To, out int known) == false)
            {
                AddNode(ref open, step.To, parent, cost, step.Move, guideCell);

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

        private void AddNode(ref PathOpenList open, int3 cell, int parent, float cost, PathMove move, int3 guideCell)
        {
            PathSearchNode node = new PathSearchNode
            {
                Cell = cell,
                Parent = parent,
                Cost = cost,
                Estimate = math.distance(cell, guideCell),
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
        private static bool TryFindGroundNear(ref PathCellFacts<ChunkBlockReader> cells, float3 feet, out int3 ground)
        {
            int3 cell = PathFootprint.CellOf(feet, cells.Agent.Width);

            for (int depth = 0; depth <= GROUND_SEARCH_DEPTH; depth++)
            {
                int3 level = cell - new int3(0, depth, 0);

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
