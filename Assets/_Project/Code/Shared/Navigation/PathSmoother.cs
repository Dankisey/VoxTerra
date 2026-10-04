using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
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

        public static void Smooth(IWorld world, PathAgent agent, PathSearchResult path, List<PathWaypoint> waypoints)
        {
            waypoints.Clear();
            List<int3> cells = path.Cells;

            if (cells.Count == 0)
                return;

            int width = agent.Width;
            AddWaypoint(cells[0], PathMove.Walk, width, waypoints);
            int anchor = 0;

            while (anchor < cells.Count - 1)
            {
                int next = anchor + 1;

                if (path.Moves[next] == PathMove.Walk)
                    next = FarthestStraightWalk(world, agent, path, anchor);

                AddWaypoint(cells[next], path.Moves[next], width, waypoints);
                anchor = next;
            }
        }

        private static int FarthestStraightWalk(IWorld world, PathAgent agent, PathSearchResult path, int anchor)
        {
            int farthest = anchor + 1;

            for (int candidate = anchor + 2; candidate < path.Cells.Count; candidate++)
            {
                bool isFlatWalk = path.Moves[candidate] == PathMove.Walk && path.Cells[candidate].y == path.Cells[anchor].y;

                if (isFlatWalk == false)
                    break;

                if (IsStraightWalkable(world, agent, path.Cells[anchor], path.Cells[candidate]) == false)
                    break;

                farthest = candidate;
            }

            return farthest;
        }

        private static bool IsStraightWalkable(IWorld world, PathAgent agent, int3 fromCell, int3 toCell)
        {
            int width = agent.Width;
            float3 from = PathFootprint.FeetOf(fromCell, width);
            float3 to = PathFootprint.FeetOf(toCell, width);
            float length = math.distance(from, to);
            int checks = (int)math.ceil(length / LINE_CHECK_STEP);

            for (int check = 1; check < checks; check++)
            {
                float3 feet = math.lerp(from, to, (float)check / checks);
                bool isBlocked = VoxelBox.IsBlocked(world, feet, agent.Radius, agent.Height, out _, out _);

                if (isBlocked || VoxelBox.IsSupported(world, feet, agent.Radius) == false)
                    return false;

                int3 cell = PathFootprint.CellOf(feet, width);
                bool isFree = PathStepRules.TryGetEntryCost(world, agent, cell, out float entryCost) && entryCost == 0f;

                if (isFree == false)
                    return false;
            }

            return true;
        }

        private static void AddWaypoint(int3 cell, PathMove move, int width, List<PathWaypoint> waypoints)
        {
            waypoints.Add(new PathWaypoint { Feet = PathFootprint.FeetOf(cell, width), Move = move });
        }
    }
}
