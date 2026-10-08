using _Project.Code.Shared.World.Chunks;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Поиск по графу связности: есть ли путь и через какие куски 8³ он идёт.</summary>
    /// <remarks>
    /// A* по областям. Переходы, которые виду не по силам или телу не по размеру, пропускаются.
    /// Переход в область, которой в графе нет, значит «здесь граф не построен»: если поиск без пути
    /// задел такую область, ответ — «не знаю», а не «пути нет». Иначе граф отказывал бы зря у края
    /// прогруженного мира.
    ///
    /// Найденный ряд областей превращается в коридор: каждой области на пути — точка, куда идти дальше,
    /// и сколько от неё останется до конца. По этим числам подробный поиск оценивает остаток. Именно
    /// области, а не куски: стена делит кусок на две области, и тупик по эту сторону стены не должен
    /// получить оценку прохода по ту.
    /// </remarks>
    public struct PathCorridorSearch
    {
        /// <summary>Сколько областей поиск по графу может просмотреть.</summary>
        private const int MAX_VISITED_REGIONS = 16384;

        private const int NO_PARENT = -1;

        public NativeHashMap<int3, PathCellFact> RegionFacts;
        public NativeArray<int> RegionParents;
        public NativeList<PathStep> RegionSteps;
        public NativeHashSet<int3> LabeledPieces;
        public NativeHashMap<int3, int3> KeyByCell;
        public NativeHashMap<int3, float4> Sums;
        public NativeList<PathCorridorNode> Nodes;
        public NativeHashMap<int3, int> NodeByRegion;
        public NativeList<PathOpenEntry> OpenEntries;
        public NativeList<int> Route;

        /// <summary>Область → точка, куда идти дальше (xyz), и путь от неё до конца (w).</summary>
        public NativeHashMap<int3, float4> Corridor;

        /// <summary>Ключ области, в которой стоит клетка: из кэша графа, а где его нет — разметкой куска, раз за поиск.</summary>
        public bool TryGetRegionKey(ChunkBlockReader blocks, PathGraphView graph, int3 cell, out int3 key)
        {
            if (graph.TryGetRegionKey(cell, out key, out bool isStandable))
                return isStandable;

            PathCellFacts<ChunkBlockReader> regionCells = new PathCellFacts<ChunkBlockReader>(blocks, PathGraphLimits.RegionBody(), RegionFacts);

            return PathRegionLabeler.TryGetKey(
                ref regionCells,
                cell,
                RegionParents,
                RegionSteps,
                LabeledPieces,
                KeyByCell,
                Sums,
                out key
            );
        }

        /// <summary>Ищет коридор от старта к цели.</summary>
        /// <param name="end">Куда ведёт коридор: цель, а если пути нет — ближайшая к ней пригодная телу клетка конечной области.</param>
        /// <param name="corridorLength">Длина коридора от старта до конца.</param>
        public PathGraphAnswer Find(
            ref PathCellFacts<ChunkBlockReader> cells,
            PathGraphView graph,
            float3 startFeet,
            float3 goalFeet,
            out float3 end,
            out float corridorLength,
            out int visitedRegions
        )
        {
            RegionFacts.Clear();
            LabeledPieces.Clear();
            KeyByCell.Clear();
            Sums.Clear();
            Nodes.Clear();
            NodeByRegion.Clear();
            Route.Clear();
            Corridor.Clear();
            ChunkBlockReader blocks = cells.Blocks;
            PathAgent agent = cells.Agent;
            startFeet = PathStepRules.SurfacePointFor(blocks, agent, startFeet);
            goalFeet = PathStepRules.SurfacePointFor(blocks, agent, goalFeet);
            end = goalFeet;
            corridorLength = 0f;
            visitedRegions = 0;

            PathCellFacts<ChunkBlockReader> regionCells = new PathCellFacts<ChunkBlockReader>(blocks, PathGraphLimits.RegionBody(), RegionFacts);
            bool hasStart = TryFindRegionNear(ref regionCells, graph, startFeet, PathGraphLimits.BODY_GROUND_DEPTH, out PathGraphRegion start);
            bool hasGoal = TryFindRegionNear(ref regionCells, graph, goalFeet, PathGraphLimits.GOAL_GROUND_DEPTH, out PathGraphRegion goal);

            if (hasStart == false || hasGoal == false)
                return PathGraphAnswer.Unknown;

            if (math.all(start.Key == goal.Key))
                return PathGraphAnswer.Route;

            return Search(ref cells, graph, start, goal, goalFeet, out end, out corridorLength, out visitedRegions);
        }

        private PathGraphAnswer Search(
            ref PathCellFacts<ChunkBlockReader> cells,
            PathGraphView graph,
            PathGraphRegion start,
            PathGraphRegion goal,
            float3 goalFeet,
            out float3 end,
            out float corridorLength,
            out int visitedRegions
        )
        {
            end = goalFeet;
            corridorLength = 0f;
            visitedRegions = 0;

            PathAgent agent = cells.Agent;
            PathOpenList open = new PathOpenList(OpenEntries);
            int heightBlocks = PathGraphLimits.HeightBlocksOf(agent);
            bool hasTouchedUnknown = false;
            int closest = 0;
            AddNode(ref open, start, NO_PARENT, 0f, goal.Center);

            while (open.TryTake(out int nodeIndex, out float cost))
            {
                PathCorridorNode node = Nodes[nodeIndex];

                if (node.IsVisited || cost > node.Cost)
                    continue;

                node.IsVisited = true;
                Nodes[nodeIndex] = node;
                visitedRegions++;

                if (node.Estimate < Nodes[closest].Estimate)
                    closest = nodeIndex;

                if (math.all(node.Key == goal.Key))
                {
                    corridorLength = WriteCorridor(nodeIndex, goalFeet);

                    return PathGraphAnswer.Route;
                }

                if (visitedRegions >= MAX_VISITED_REGIONS)
                    return PathGraphAnswer.Unknown;

                hasTouchedUnknown |= OfferLinks(graph, ref open, nodeIndex, node, agent, heightBlocks, goal.Center);
            }

            if (hasTouchedUnknown)
                return PathGraphAnswer.Unknown;

            PathCorridorNode last = Nodes[closest];
            end = TryFindClosestFeet(ref cells, graph, last.Key, goalFeet, out float3 closestFeet)
                ? closestFeet
                : last.Center;
            corridorLength = WriteCorridor(closest, end);

            return PathGraphAnswer.NoRoute;
        }

        /// <remarks>Область целиком лежит в одном куске 8³: выбор конца ограничен 512 клетками, без нового обхода мира.</remarks>
        private bool TryFindClosestFeet(
            ref PathCellFacts<ChunkBlockReader> cells,
            PathGraphView graph,
            int3 region,
            float3 goalFeet,
            out float3 closestFeet
        )
        {
            int3 piece = PathGraphLimits.PieceOf(region);
            float closestDistance = float.MaxValue;
            closestFeet = default(float3);
            bool hasClosest = false;

            for (int index = 0; index < PathGraphLimits.PIECE_VOLUME; index++)
            {
                int3 cell = PathGraphLimits.CellAt(piece, index);
                bool isInRegion = TryGetRegionKey(cells.Blocks, graph, cell, out int3 key) && math.all(key == region);

                if (isInRegion == false)
                    continue;

                bool canStand = cells.IsStandable(cell) && cells.TryGetEntryCost(cell, out _);

                if (canStand == false)
                    continue;

                float3 feet = PathFootprint.FeetOf(cell, cells.Agent.Width);
                float distance = math.distancesq(feet, goalFeet);

                if (distance >= closestDistance)
                    continue;

                closestDistance = distance;
                closestFeet = feet;
                hasClosest = true;
            }

            return hasClosest;
        }

        /// <returns><c>true</c>, если какой-то переход вёл туда, где графа нет.</returns>
        private bool OfferLinks(
            PathGraphView graph,
            ref PathOpenList open,
            int nodeIndex,
            PathCorridorNode node,
            PathAgent agent,
            int heightBlocks,
            float3 goalCenter
        )
        {
            bool hasTouchedUnknown = false;

            if (graph.TryGetFirstLink(node.Key, out PathGraphLink link, out NativeParallelMultiHashMapIterator<int3> iterator) == false)
                return false;

            do
            {
                if (link.CanBeUsedBy(agent, heightBlocks) == false)
                    continue;

                if (graph.TryGetRegion(link.To, out PathGraphRegion target) == false)
                {
                    hasTouchedUnknown = true;

                    continue;
                }

                Offer(ref open, nodeIndex, node.Cost + link.Cost, target, goalCenter);
            }
            while (graph.TryGetNextLink(out link, ref iterator));

            return hasTouchedUnknown;
        }

        private void Offer(ref PathOpenList open, int parent, float cost, PathGraphRegion region, float3 goalCenter)
        {
            if (NodeByRegion.TryGetValue(region.Key, out int known) == false)
            {
                AddNode(ref open, region, parent, cost, goalCenter);

                return;
            }

            PathCorridorNode node = Nodes[known];

            if (node.IsVisited || cost >= node.Cost)
                return;

            node.Parent = parent;
            node.Cost = cost;
            Nodes[known] = node;
            open.Add(known, cost, node.Estimate);
        }

        private void AddNode(ref PathOpenList open, PathGraphRegion region, int parent, float cost, float3 goalCenter)
        {
            PathCorridorNode node = new PathCorridorNode
            {
                Key = region.Key,
                Center = region.Center,
                Parent = parent,
                Cost = cost,
                Estimate = math.distance(region.Center, goalCenter)
            };

            int index = Nodes.Length;
            Nodes.Add(node);
            NodeByRegion.Add(region.Key, index);
            open.Add(index, cost, node.Estimate);
        }

        /// <summary>Записывает коридор от старта до узла; возвращает его длину.</summary>
        /// <remarks>Точка «куда идти дальше» у области — середина следующей области пути, у последней — конец.</remarks>
        private float WriteCorridor(int lastNode, float3 endPoint)
        {
            for (int index = lastNode; index != NO_PARENT; index = Nodes[index].Parent)
                Route.Add(index);

            float remaining = 0f;
            float3 next = endPoint;

            for (int index = 0; index < Route.Length; index++)
            {
                PathCorridorNode node = Nodes[Route[index]];
                Corridor[node.Key] = new float4(next, remaining);

                remaining += math.distance(node.Center, next);
                next = node.Center;
            }

            return remaining;
        }

        private bool TryFindRegionNear(
            ref PathCellFacts<ChunkBlockReader> regionCells,
            PathGraphView graph,
            float3 feet,
            int depth,
            out PathGraphRegion region
        )
        {
            int3 cell = PathFootprint.CellOf(feet, 1);

            for (int below = 0; below <= depth; below++)
            {
                int3 level = cell - new int3(0, below, 0);

                if (TryGetRegionAt(ref regionCells, graph, level, out region, out bool isUnknown))
                    return true;

                if (isUnknown)
                    return false;

                for (int side = 0; side < PathStepRules.DIRECTION_COUNT; side++)
                {
                    if (TryGetRegionAt(ref regionCells, graph, level + PathStepRules.DirectionAt(side), out region, out isUnknown))
                        return true;

                    if (isUnknown)
                        return false;
                }
            }

            region = default(PathGraphRegion);

            return false;
        }

        private bool TryGetRegionAt(
            ref PathCellFacts<ChunkBlockReader> regionCells,
            PathGraphView graph,
            int3 cell,
            out PathGraphRegion region,
            out bool isUnknown
        )
        {
            region = default(PathGraphRegion);
            isUnknown = false;

            bool isKnownToCache = graph.TryGetRegionKey(cell, out int3 key, out bool isStandable);

            if (isKnownToCache && isStandable == false)
                return false;

            if (isKnownToCache == false)
            {
                bool hasKey = PathRegionLabeler.TryGetKey(
                    ref regionCells,
                    cell,
                    RegionParents,
                    RegionSteps,
                    LabeledPieces,
                    KeyByCell,
                    Sums,
                    out key
                );

                if (hasKey == false)
                    return false;
            }

            if (graph.TryGetRegion(key, out region))
                return true;

            isUnknown = true;

            return false;
        }
    }

    /// <summary>Область, просмотренная поиском по графу.</summary>
    public struct PathCorridorNode
    {
        public int3 Key;
        public float3 Center;
        public int Parent;
        public float Cost;
        public float Estimate;
        public bool IsVisited;
    }
}
