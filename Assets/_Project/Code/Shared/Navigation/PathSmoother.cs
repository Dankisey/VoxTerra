using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Убирает из пути лишние клетки там, где тело может пройти по прямой.</summary>
    /// <remarks>
    /// Клетки идут шагом в восемь сторон, и наискось под углом путь вышел бы лесенкой. Срезаются только
    /// шаги по ровному на одной высоте: ступень, сход, прыжок и вскарабкивание начинаются из своей клетки,
    /// и точка перед ними остаётся. Прямая проверяется коробками тела с шагом мельче блока и не должна
    /// заходить в воду или на кромку: срез через реку сделал бы путь дороже найденного.
    /// </remarks>
    public static class PathSmoother
    {
        /// <summary>Шаг проверки прямой, в метрах: много меньше блока, чтобы угол не проскочил между коробками.</summary>
        private const float LINE_CHECK_STEP = 0.1f;

        /// <summary>
        /// Дальше скольких клеток прямую не ищут: каждая попытка заново проверяет всю прямую, и без предела
        /// длинный путь по ровному стоил бы квадрат своей длины. Двенадцать клеток — прямая в 12–17 м.
        /// </summary>
        private const int MAX_STRAIGHT_CELLS = 12;

        public static void Smooth<TBlocks>(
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

        private static int FarthestStraightWalk<TBlocks>(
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

        private static bool IsStraightWalkable<TBlocks>(in TBlocks blocks, PathAgent agent, int3 fromCell, int3 toCell)
            where TBlocks : IBlockReader
        {
            int width = agent.Width;
            float3 from = PathFootprint.FeetOf(fromCell, width);
            float3 to = PathFootprint.FeetOf(toCell, width);
            float length = math.distance(from, to);
            int checks = (int)math.ceil(length / LINE_CHECK_STEP);
            int3 checkedCell = fromCell;

            for (int check = 1; check < checks; check++)
            {
                float3 feet = math.lerp(from, to, (float)check / checks);
                bool isBlocked = VoxelBox.IsBlocked(blocks, feet, agent.Radius, agent.Height, out _, out _);

                if (isBlocked || VoxelBox.IsSupported(blocks, feet, agent.Radius) == false)
                    return false;

                int3 cell = PathFootprint.CellOf(feet, width);

                if (math.all(cell == checkedCell))
                    continue;

                checkedCell = cell;
                bool isFree = PathStepRules.TryGetEntryCost(blocks, agent, cell, out float entryCost) && entryCost == 0f;

                if (isFree == false)
                    return false;
            }

            return true;
        }

        private static void AddWaypoint(int3 cell, PathMove move, int width, NativeList<PathWaypoint> waypoints)
        {
            waypoints.Add(new PathWaypoint { Feet = PathFootprint.FeetOf(cell, width), Move = move });
        }
    }
}
