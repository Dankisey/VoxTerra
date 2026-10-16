using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Общий A* по клеткам: очередь, узлы, переписывание на более дешёвый ход и запись найденных клеток.</summary>
    /// <remarks>О способах передвижения не знает: соседей, бюджет и ранний конец спрашивает у правил режима.</remarks>
    public struct PathSearchCore
    {
        public const int NO_PARENT = -1;

        public NativeList<PathSearchNode> Nodes;
        public NativeHashMap<int3, int> NodeByCell;
        public NativeList<PathStep> Steps;
        public NativeList<int3> Cells;
        public NativeList<PathMove> Moves;
        public NativeList<int3> VisitedCells;

        private readonly bool _recordsVisitedCells;
        private readonly int _maxVisitedNodes;
        private PathOpenList _open;

        public PathSearchCore(
            NativeList<PathSearchNode> nodes,
            NativeHashMap<int3, int> nodeByCell,
            NativeList<PathOpenEntry> openEntries,
            NativeList<PathStep> steps,
            NativeList<int3> cells,
            NativeList<PathMove> moves,
            NativeList<int3> visitedCells,
            PathQuery query
        )
        {
            Nodes = nodes;
            NodeByCell = nodeByCell;
            Steps = steps;
            Cells = cells;
            Moves = moves;
            VisitedCells = visitedCells;
            _recordsVisitedCells = query.RecordsVisitedCells;
            _maxVisitedNodes = query.MaxVisitedNodes;
            _open = new PathOpenList(openEntries);
        }

        public void Search<TRules>(ref TRules rules, int3 start, PathMove startMove, int3 goal, PathEstimate estimate, ref PathSearchSummary summary)
            where TRules : struct, IPathSearchRules
        {
            AddNode(start, NO_PARENT, 0f, startMove, estimate);
            int closest = 0;

            while (_open.TryTake(out int nodeIndex, out float cost))
            {
                PathSearchNode node = Nodes[nodeIndex];
                bool isOutdated = node.IsVisited || cost > node.Cost;

                if (isOutdated)
                    continue;

                if (rules.TrySpendVisit() == false)
                {
                    summary.Failure = PathFailure.NodeLimit;
                    WritePath(closest);

                    return;
                }

                node.IsVisited = true;
                Nodes[nodeIndex] = node;
                summary.VisitedNodes++;

                if (_recordsVisitedCells)
                    VisitedCells.Add(node.Cell);

                if (rules.IsCloser(node, Nodes[closest], summary))
                    closest = nodeIndex;

                if (math.all(node.Cell == goal))
                {
                    summary.ReachesGoal = true;
                    WritePath(nodeIndex);

                    return;
                }

                if (rules.TryEndEarly(ref this, nodeIndex, ref summary))
                    return;

                if (summary.VisitedNodes >= _maxVisitedNodes)
                {
                    summary.Failure = PathFailure.NodeLimit;
                    WritePath(closest);

                    return;
                }

                rules.FindSteps(node.Cell, Steps);

                for (int index = 0; index < Steps.Length; index++)
                {
                    PathStep step = Steps[index];
                    Offer(nodeIndex, node.Cost + step.Cost, step, estimate);
                }
            }

            summary.Failure = rules.FailureWhenNothingLeft;
            WritePath(closest);
        }

        /// <summary>Пишет клетки от начала поиска до узла по цепочке родителей.</summary>
        public void WritePath(int lastNode)
        {
            for (int index = lastNode; index != NO_PARENT; index = Nodes[index].Parent)
            {
                Cells.Add(Nodes[index].Cell);
                Moves.Add(Nodes[index].Move);
            }

            Reverse(Cells);
            Reverse(Moves);
        }

        public static bool IsCloserByEstimate(in PathSearchNode candidate, in PathSearchNode closest)
        {
            if (candidate.Estimate != closest.Estimate)
                return candidate.Estimate < closest.Estimate;

            return candidate.Cost < closest.Cost;
        }

        private void Offer(int parent, float cost, PathStep step, PathEstimate estimate)
        {
            if (NodeByCell.TryGetValue(step.To, out int known) == false)
            {
                AddNode(step.To, parent, cost, step.Move, estimate);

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
            _open.Add(known, cost, node.Estimate);
        }

        private void AddNode(int3 cell, int parent, float cost, PathMove move, PathEstimate estimate)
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
            _open.Add(index, cost, node.Estimate);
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
