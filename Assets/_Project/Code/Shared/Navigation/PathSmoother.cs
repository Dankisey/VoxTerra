using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{

    public readonly struct PathSmoother
    {

        private const float LINE_CHECK_STEP = 0.1f;

        private const int MAX_STRAIGHT_CELLS = 12;

        public void Smooth<TBlocks>(
            in TBlocks blocks,
            PathAgent agent,
            NativeList<int3> cells,
            NativeList<PathMove> moves,
            NativeList<PathWaypoint> waypoints
        )
            where TBlocks : IBlockReader
        {
            waypoints.Clear();

            if (cells.Length == 0)
                return;

            int width = agent.Width;
            AddWaypoint(cells[0], PathMove.Walk, width, waypoints);
            int anchor = 0;

            while (anchor < cells.Length - 1)
            {
                int next = anchor + 1;

                if (moves[next] == PathMove.Walk)
                    next = FarthestStraightWalk(blocks, agent, cells, moves, anchor);

                AddWaypoint(cells[next], moves[next], width, waypoints);
                anchor = next;
            }
        }

        private int FarthestStraightWalk<TBlocks>(
            in TBlocks blocks,
            PathAgent agent,
            NativeList<int3> cells,
            NativeList<PathMove> moves,
            int anchor
        )
            where TBlocks : IBlockReader
        {
            int farthest = anchor + 1;
            int lastCandidate = math.min(cells.Length - 1, anchor + MAX_STRAIGHT_CELLS);

            for (int candidate = anchor + 2; candidate <= lastCandidate; candidate++)
            {
                bool isFlatWalk = moves[candidate] == PathMove.Walk && cells[candidate].y == cells[anchor].y;

                if (isFlatWalk == false)
                    break;

                if (IsStraightWalkable(blocks, agent, cells[anchor], cells[candidate]) == false)
                    break;

                farthest = candidate;
            }

            return farthest;
        }

        private bool IsStraightWalkable<TBlocks>(in TBlocks blocks, PathAgent agent, int3 fromCell, int3 toCell)
            where TBlocks : IBlockReader
        {
            int width = agent.Width;
            float3 from = default(PathFootprint).FeetOf(fromCell, width);
            float3 to = default(PathFootprint).FeetOf(toCell, width);
            float length = math.distance(from, to);
            int checks = (int)math.ceil(length / LINE_CHECK_STEP);
            int3 checkedCell = fromCell;

            for (int check = 1; check < checks; check++)
            {
                float3 feet = math.lerp(from, to, (float)check / checks);
                bool isBlocked = default(VoxelBox).IsBlocked(blocks, feet, agent.Radius, agent.Height, out _, out _);

                if (isBlocked || default(VoxelBox).IsSupported(blocks, feet, agent.Radius) == false)
                    return false;

                int3 cell = default(PathFootprint).CellOf(feet, width);

                if (math.all(cell == checkedCell))
                    continue;

                checkedCell = cell;
                bool isFree = default(PathStepRules).TryGetEntryCost(blocks, agent, cell, out float entryCost) && entryCost == 0f;

                if (isFree == false)
                    return false;
            }

            return true;
        }

        private void AddWaypoint(int3 cell, PathMove move, int width, NativeList<PathWaypoint> waypoints)
        {
            waypoints.Add(new PathWaypoint { Feet = default(PathFootprint).FeetOf(cell, width), Move = move });
        }
    }
}
