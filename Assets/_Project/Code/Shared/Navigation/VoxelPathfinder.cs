using System.Collections.Generic;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Ищет путь по клеткам вокселей поиском A* с пределом просмотренных клеток.</summary>
    /// <remarks>
    /// Оценка остатка — расстояние по прямой: цена каждого хода не меньше его длины, поэтому найденный
    /// путь самый дешёвый. Предел нужен для цели, до которой пути нет: без него поиск обошёл бы всю
    /// достижимую область. Ответ «пути нет» без такого обхода даст граф связности (шаг 6 вехи M7).
    /// Экземпляр держит рабочие списки и не потокобезопасен; поиски идут по одному.
    /// </remarks>
    public sealed class VoxelPathfinder
    {
        /// <summary>Насколько ниже висящего в воздухе тела искать землю под ним, в блоках.</summary>
        private const int GROUND_SEARCH_DEPTH = 8;

        private const int NO_PARENT = -1;

        private static readonly int3 Down = new int3(0, -1, 0);

        private static readonly int3[] SideOffsets =
        {
            new int3(0, 0, 1),
            new int3(1, 0, 0),
            new int3(0, 0, -1),
            new int3(-1, 0, 0),
            new int3(1, 0, 1),
            new int3(1, 0, -1),
            new int3(-1, 0, -1),
            new int3(-1, 0, 1)
        };

        private readonly List<SearchNode> _nodes = new List<SearchNode>();
        private readonly Dictionary<int3, int> _nodeByCell = new Dictionary<int3, int>();
        private readonly PathOpenList _open = new PathOpenList();
        private readonly List<PathStep> _steps = new List<PathStep>();
        private readonly PathCellFacts _cells = new PathCellFacts();

        public void Find(IWorld world, PathQuery query, PathSearchResult result)
        {
            result.Clear();
            _nodes.Clear();
            _nodeByCell.Clear();
            _open.Clear();

            PathAgent agent = query.Agent;
            _cells.Begin(world, agent);

            if (TryFindGroundNear(world, agent, query.StartFeet, out int3 start) == false)
            {
                result.Failure = PathFailure.StartNotStandable;

                return;
            }

            int3 goal = TryFindGroundNear(world, agent, query.GoalFeet, out int3 groundUnderGoal)
                ? groundUnderGoal
                : PathFootprint.CellOf(query.GoalFeet, agent.Width);

            AddNode(start, NO_PARENT, 0f, PathMove.Walk, goal);
            Search(query, goal, result);
        }

        private void Search(PathQuery query, int3 goal, PathSearchResult result)
        {
            int closest = 0;

            while (_open.TryTake(out int nodeIndex, out float cost))
            {
                SearchNode node = _nodes[nodeIndex];
                bool isOutdated = node.IsVisited || cost > node.Cost;

                if (isOutdated)
                    continue;

                node.IsVisited = true;
                _nodes[nodeIndex] = node;
                result.VisitedNodes++;

                if (query.RecordsVisitedCells)
                    result.VisitedCells.Add(node.Cell);

                if (IsCloserToGoal(node, _nodes[closest]))
                    closest = nodeIndex;

                if (math.all(node.Cell == goal))
                {
                    result.ReachesGoal = true;
                    WritePath(nodeIndex, result);

                    return;
                }

                if (result.VisitedNodes >= query.MaxVisitedNodes)
                {
                    result.Failure = PathFailure.NodeLimit;
                    WritePath(closest, result);

                    return;
                }

                PathStepRules.FindSteps(_cells, node.Cell, _steps);

                foreach (PathStep step in _steps)
                    Offer(nodeIndex, node.Cost + step.Cost, step, goal);
            }

            result.Failure = PathFailure.Unreachable;
            WritePath(closest, result);
        }

        private void Offer(int parent, float cost, PathStep step, int3 goal)
        {
            if (_nodeByCell.TryGetValue(step.To, out int known) == false)
            {
                AddNode(step.To, parent, cost, step.Move, goal);

                return;
            }

            SearchNode node = _nodes[known];
            bool isCheaper = node.IsVisited == false && cost < node.Cost;

            if (isCheaper == false)
                return;

            node.Parent = parent;
            node.Cost = cost;
            node.Move = step.Move;
            _nodes[known] = node;
            _open.Add(known, cost, node.Estimate);
        }

        private void AddNode(int3 cell, int parent, float cost, PathMove move, int3 goal)
        {
            SearchNode node = new SearchNode
            {
                Cell = cell,
                Parent = parent,
                Cost = cost,
                Estimate = math.distance(cell, goal),
                Move = move
            };

            int index = _nodes.Count;
            _nodes.Add(node);
            _nodeByCell.Add(cell, index);
            _open.Add(index, cost, node.Estimate);
        }

        private void WritePath(int lastNode, PathSearchResult result)
        {
            for (int index = lastNode; index != NO_PARENT; index = _nodes[index].Parent)
            {
                result.Cells.Add(_nodes[index].Cell);
                result.Moves.Add(_nodes[index].Move);
            }

            result.Cells.Reverse();
            result.Moves.Reverse();
        }

        /// <remarks>
        /// Тело в прыжке или полёте висит над землёй, а стоящее у края — наполовину над пустотой, и его
        /// собственная клетка без опоры. Поэтому сначала клетка под ступнями и соседние, затем ниже.
        /// </remarks>
        private static bool TryFindGroundNear(IWorld world, PathAgent agent, float3 feet, out int3 ground)
        {
            int3 cell = PathFootprint.CellOf(feet, agent.Width);

            for (int depth = 0; depth <= GROUND_SEARCH_DEPTH; depth++)
            {
                int3 level = cell + Down * depth;

                if (TryFindStandableAround(world, agent, level, out ground))
                    return true;
            }

            ground = cell;

            return false;
        }

        private static bool TryFindStandableAround(IWorld world, PathAgent agent, int3 cell, out int3 standable)
        {
            standable = cell;

            if (PathStepRules.IsStandable(world, agent, cell))
                return true;

            foreach (int3 offset in SideOffsets)
            {
                standable = cell + offset;

                if (PathStepRules.IsStandable(world, agent, standable))
                    return true;
            }

            standable = cell;

            return false;
        }

        /// <remarks>Ближе к цели — меньше остаток; при равном остатке дешевле дорога до клетки.</remarks>
        private static bool IsCloserToGoal(SearchNode candidate, SearchNode closest)
        {
            if (candidate.Estimate != closest.Estimate)
                return candidate.Estimate < closest.Estimate;

            return candidate.Cost < closest.Cost;
        }

        private struct SearchNode
        {
            public int3 Cell;
            public int Parent;
            public float Cost;
            public float Estimate;
            public PathMove Move;
            public bool IsVisited;
        }
    }
}
