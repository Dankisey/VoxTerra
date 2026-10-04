using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Куда тело может пойти из клетки: шаг, ступень, сход, прыжок через разрыв, вскарабкивание.</summary>
    /// <remarks>
    /// Проходимость читается теми же <see cref="VoxelBox.IsBlocked"/> и <see cref="VoxelBox.IsSupported"/>,
    /// что у движения, и прямо из мира, без кэша: кэш пришлось бы сбрасывать на каждую правку блока.
    /// По диагонали тело идёт, только если обе прямые соседние клетки свободны: иначе оно срезало бы угол
    /// блока и упёрлось бы в него. Прыжок и вскарабкивание — только по прямой: так их проще проверить,
    /// а диагональ складывается из двух ходов.
    /// </remarks>
    public static class PathStepRules
    {
        /// <summary>На сколько блоков вокруг тела вода делает клетку кромкой.</summary>
        private const int WATER_EDGE_REACH = 1;

        private static readonly int3 Up = new int3(0, 1, 0);

        /// <summary>Порядок постоянный: от него зависит, какой из равных по цене путей найдётся.</summary>
        private static readonly int3[] Directions =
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

        /// <summary>Тело помещается в клетке и стоит на опоре.</summary>
        public static bool IsStandable(IWorld world, PathAgent agent, int3 cell)
        {
            return HasRoom(world, agent, cell) && IsSupported(world, agent, cell);
        }

        /// <summary>Тело помещается в клетке, ни во что не упираясь.</summary>
        public static bool HasRoom(IWorld world, PathAgent agent, int3 cell)
        {
            float3 feet = PathFootprint.FeetOf(cell, agent.Width);

            return VoxelBox.IsBlocked(world, feet, agent.Radius, agent.Height, out _, out _) == false;
        }

        /// <summary>Под телом в клетке есть на что встать.</summary>
        public static bool IsSupported(IWorld world, PathAgent agent, int3 cell)
        {
            float3 feet = PathFootprint.FeetOf(cell, agent.Width);

            return VoxelBox.IsSupported(world, feet, agent.Radius);
        }

        /// <summary>Надбавка за то, что ступни в этой клетке; <c>false</c> — виду туда нельзя.</summary>
        public static bool TryGetEntryCost(IWorld world, PathAgent agent, int3 cell, out float cost)
        {
            float3 feet = PathFootprint.FeetOf(cell, agent.Width);
            int2 footprintMin = FootprintMinOf(feet, agent.Radius);
            int2 footprintMax = FootprintMaxOf(feet, agent.Radius);

            int2 nearMin = footprintMin - WATER_EDGE_REACH;
            int2 nearMax = footprintMax + WATER_EDGE_REACH;
            bool isInWater = HasWater(world, footprintMin, footprintMax, cell.y);

            // Берег стоит над рекой: вода у кромки бывает и на уровне ступней, и на уровне опоры.
            bool isNearWater = HasWater(world, nearMin, nearMax, cell.y) || HasWater(world, nearMin, nearMax, cell.y - 1);

            if (isInWater)
                cost = agent.Costs.Water;
            else if (isNearWater)
                cost = agent.Costs.WaterEdge;
            else
                cost = 0f;

            return cost >= 0f;
        }

        /// <summary>Заполняет список всеми ходами из клетки.</summary>
        public static void FindSteps(PathCellFacts cells, int3 from, List<PathStep> steps)
        {
            steps.Clear();

            foreach (int3 direction in Directions)
                AddStepsToward(cells, from, direction, steps);
        }

        private static void AddStepsToward(PathCellFacts cells, int3 from, int3 direction, List<PathStep> steps)
        {
            int3 next = from + direction;
            bool isDiagonal = direction.x != 0 && direction.z != 0;

            if (cells.HasRoom(next) == false)
            {
                TryAddRise(cells, from, direction, steps);

                return;
            }

            if (isDiagonal && HasCornerRoom(cells, from, direction, 0) == false)
                return;

            if (cells.IsSupported(next))
            {
                TryAdd(cells, next, PathMove.Walk, FlatLengthOf(direction), steps);

                return;
            }

            TryAddFall(cells, next, FlatLengthOf(direction), steps);

            if (isDiagonal == false)
                TryAddJump(cells, from, direction, steps);
        }

        /// <remarks>
        /// Поднимается тело в своём столбе, поэтому место над ним проверяется на каждой высоте: потолок над
        /// головой не пускает ни на ступень, ни на стену. Первый свободный верх — тот, на который тело встанет;
        /// если он висит без опоры, подъёма нет.
        /// </remarks>
        private static void TryAddRise(PathCellFacts cells, int3 from, int3 direction, List<PathStep> steps)
        {
            PathAgent agent = cells.Agent;
            bool isDiagonal = direction.x != 0 && direction.z != 0;
            int highestRise = math.max(agent.StepBlocks, agent.CanClimb ? agent.ClimbBlocks : 0);

            for (int rise = 1; rise <= highestRise; rise++)
            {
                bool isClimb = rise > agent.StepBlocks;
                bool isLiftBlocked = cells.HasRoom(from + Up * rise) == false;

                if (isLiftBlocked || (isClimb && isDiagonal))
                    return;

                int3 top = from + direction + Up * rise;

                if (cells.HasRoom(top) == false)
                    continue;

                if (isDiagonal && HasCornerRoom(cells, from, direction, rise) == false)
                    return;

                if (cells.IsSupported(top) == false)
                    return;

                float length = math.sqrt(FlatLengthOf(direction) * FlatLengthOf(direction) + rise * rise);
                float extra = isClimb ? agent.Costs.ClimbPerBlock * rise : agent.Costs.StepUp;
                PathMove move = isClimb ? PathMove.Climb : PathMove.StepUp;
                TryAdd(cells, top, move, length + extra, steps);

                return;
            }
        }

        private static void TryAddFall(PathCellFacts cells, int3 overEdge, float flatLength, List<PathStep> steps)
        {
            PathAgent agent = cells.Agent;

            for (int drop = 1; drop <= agent.FallBlocks; drop++)
            {
                int3 below = overEdge - Up * drop;

                if (cells.HasRoom(below) == false)
                    return;

                if (cells.IsSupported(below) == false)
                    continue;

                float length = math.sqrt(flatLength * flatLength + drop * drop);
                TryAdd(cells, below, PathMove.Fall, length + agent.Costs.FallPerBlock * drop, steps);

                return;
            }
        }

        /// <remarks>
        /// Над разрывом тело должно пройти на блок выше ступней: дугу прыжка граф не считает, а дальность
        /// у вида и так занижена. Посадка — ближайшая клетка на той же высоте.
        /// </remarks>
        private static void TryAddJump(PathCellFacts cells, int3 from, int3 direction, List<PathStep> steps)
        {
            PathAgent agent = cells.Agent;

            if (agent.CanJump == false || cells.HasRoom(from + Up) == false)
                return;

            for (int distance = 2; distance <= agent.JumpBlocks; distance++)
            {
                int3 over = from + direction * (distance - 1);
                bool isArcFree = cells.HasRoom(over) && cells.HasRoom(over + Up);

                if (isArcFree == false)
                    return;

                int3 landing = from + direction * distance;

                if (cells.IsStandable(landing) == false)
                    continue;

                TryAdd(cells, landing, PathMove.Jump, distance + agent.Costs.Jump, steps);

                return;
            }
        }

        private static void TryAdd(PathCellFacts cells, int3 to, PathMove move, float cost, List<PathStep> steps)
        {
            if (cells.TryGetEntryCost(to, out float entryCost) == false)
                return;

            steps.Add(new PathStep { To = to, Move = move, Cost = cost + entryCost });
        }

        private static bool HasCornerRoom(PathCellFacts cells, int3 from, int3 direction, int rise)
        {
            int3 alongX = from + new int3(direction.x, rise, 0);
            int3 alongZ = from + new int3(0, rise, direction.z);

            return cells.HasRoom(alongX) && cells.HasRoom(alongZ);
        }

        private static float FlatLengthOf(int3 direction)
        {
            bool isDiagonal = direction.x != 0 && direction.z != 0;

            return isDiagonal ? math.SQRT2 : 1f;
        }

        private static bool HasWater(IWorld world, int2 min, int2 max, int y)
        {
            for (int z = min.y; z <= max.y; z++)
            {
                for (int x = min.x; x <= max.x; x++)
                {
                    if (world.GetBlock(new int3(x, y, z)) == BlockType.Water)
                        return true;
                }
            }

            return false;
        }

        private static int2 FootprintMinOf(float3 feet, float radius)
        {
            float reach = radius - MovementConstants.COLLISION_EPSILON;

            return (int2)math.floor(feet.xz - reach);
        }

        private static int2 FootprintMaxOf(float3 feet, float radius)
        {
            float reach = radius - MovementConstants.COLLISION_EPSILON;

            return (int2)math.ceil(feet.xz + reach) - 1;
        }
    }
}
