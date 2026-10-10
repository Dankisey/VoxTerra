using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Куда тело может пойти из клетки: шаг, ступень, сход, прыжок через разрыв, вскарабкивание.</summary>
    /// <remarks>
    /// Проходимость читается теми же <see cref="VoxelBox.IsBlocked{TBlocks}"/> и <see cref="VoxelBox.IsSupported{TBlocks}"/>,
    /// что у движения, и прямо из мира, без постоянного кэша: кэш пришлось бы сбрасывать на каждую правку блока.
    /// По диагонали тело идёт, только если обе прямые соседние клетки свободны: иначе оно срезало бы угол
    /// блока и упёрлось бы в него. Прыжок и вскарабкивание — только по прямой: так их проще проверить,
    /// а диагональ складывается из двух ходов. Код работает и в задании Burst, поэтому без managed-массивов.
    ///
    /// Вода. Пловцу опора — и поверхность: клетка в верхнем блоке воды, когда над ним не вода. Туда сходят
    /// с берега, по ней плывут шагом, а с неё всходят на берег на блок выше ступени — движение меряет ступень
    /// от поверхности, а поверхность на блок выше ступней такой клетки. Клетка, где вода накрывает тело
    /// с головой, закрыта всем, кроме пловца на поверхности: под водой не ходят и не ныряют.
    /// </remarks>
    public static class PathStepRules
    {
        public const int DIRECTION_COUNT = 8;

        /// <summary>На сколько блоков вокруг тела вода делает клетку кромкой.</summary>
        private const int WATER_EDGE_REACH = 1;

        /// <summary>Вода над ступнями клетки поверхности — ровно её блок; с запасом на ошибку float.</summary>
        private const float SURFACE_DEPTH = 1.001f;

        /// <summary>Насколько выше ступени всходит пловец с поверхности: поверхность на блок выше ступней.</summary>
        private const int RISE_FROM_SURFACE = 1;
        private const int MAX_SURFACE_BLOCKS = WorldConstants.WORLD_HEIGHT_BLOCKS;

        private static int3 Up => new int3(0, 1, 0);

        /// <summary>Направление хода по номеру; порядок постоянный — от него зависит, какой из равных путей найдётся.</summary>
        public static int3 DirectionAt(int index)
        {
            switch (index)
            {
                case 0:
                    return new int3(0, 0, 1);

                case 1:
                    return new int3(1, 0, 0);

                case 2:
                    return new int3(0, 0, -1);

                case 3:
                    return new int3(-1, 0, 0);

                case 4:
                    return new int3(1, 0, 1);

                case 5:
                    return new int3(1, 0, -1);

                case 6:
                    return new int3(-1, 0, -1);

                default:
                    return new int3(-1, 0, 1);
            }
        }

        /// <summary>Тело помещается в клетке и стоит на опоре.</summary>
        public static bool IsStandable<TBlocks>(in TBlocks blocks, PathAgent agent, int3 cell)
            where TBlocks : IBlockReader
        {
            return HasRoom(blocks, agent, cell) && IsSupported(blocks, agent, cell);
        }

        /// <summary>Тело помещается в клетке, ни во что не упираясь.</summary>
        public static bool HasRoom<TBlocks>(in TBlocks blocks, PathAgent agent, int3 cell)
            where TBlocks : IBlockReader
        {
            float3 feet = PathFootprint.FeetOf(cell, agent.Width);

            return VoxelBox.IsBlocked(blocks, feet, agent.Radius, agent.Height, out _, out _) == false;
        }

        /// <summary>Под телом в клетке есть на что встать; пловцу — и поверхность воды.</summary>
        public static bool IsSupported<TBlocks>(in TBlocks blocks, PathAgent agent, int3 cell)
            where TBlocks : IBlockReader
        {
            float3 feet = PathFootprint.FeetOf(cell, agent.Width);

            return VoxelBox.IsSupported(blocks, feet, agent.Radius) || IsAfloat(blocks, agent, cell);
        }

        /// <summary>Пловец держится в этой клетке на поверхности: она в верхнем блоке воды.</summary>
        public static bool IsAfloat<TBlocks>(in TBlocks blocks, PathAgent agent, int3 cell)
            where TBlocks : IBlockReader
        {
            if (agent.CanSwim == false)
                return false;

            float waterDepth = WaterDepth.Of(blocks, PathFootprint.FeetOf(cell, agent.Width));

            return waterDepth > 0f && waterDepth <= SURFACE_DEPTH;
        }

        /// <summary>Начало и цель пловца под водой проецируются в верхний блок того же столба воды.</summary>
        /// <remarks>Общий расчёт для детального поиска и графа: моб всплывает, а за нырнувшей целью плывёт по поверхности.</remarks>
        public static float3 SurfacePointFor<TBlocks>(in TBlocks blocks, PathAgent agent, float3 feet)
            where TBlocks : IBlockReader
        {
            if (agent.CanSwim == false)
                return feet;

            int3 cell = (int3)math.floor(feet);

            if (blocks.GetBlock(cell) != BlockType.Water)
                return feet;

            int highest = cell.y + MAX_SURFACE_BLOCKS;

            while (cell.y < highest && blocks.GetBlock(cell + Up) == BlockType.Water)
                cell.y++;

            feet.y = cell.y;

            return feet;
        }

        /// <summary>Надбавка за то, что ступни в этой клетке; <c>false</c> — виду туда нельзя.</summary>
        public static bool TryGetEntryCost<TBlocks>(in TBlocks blocks, PathAgent agent, int3 cell, out float cost)
            where TBlocks : IBlockReader
        {
            float3 feet = PathFootprint.FeetOf(cell, agent.Width);
            bool isUnderWater = WaterDepth.Of(blocks, feet) >= agent.Height;

            if (isUnderWater && IsAfloat(blocks, agent, cell) == false)
            {
                cost = PathCosts.FORBIDDEN;

                return false;
            }

            int2 footprintMin = FootprintMinOf(feet, agent.Radius);
            int2 footprintMax = FootprintMaxOf(feet, agent.Radius);
            int2 nearMin = footprintMin - WATER_EDGE_REACH;
            int2 nearMax = footprintMax + WATER_EDGE_REACH;
            bool isInWater = HasWater(blocks, footprintMin, footprintMax, cell.y);

            // Берег стоит над рекой: вода у кромки бывает и на уровне ступней, и на уровне опоры.
            bool isNearWater = HasWater(blocks, nearMin, nearMax, cell.y) || HasWater(blocks, nearMin, nearMax, cell.y - 1);

            if (isInWater)
                cost = agent.Costs.Water;
            else if (isNearWater)
                cost = agent.Costs.WaterEdge;
            else
                cost = 0f;

            return cost >= 0f;
        }

        /// <summary>Заполняет список всеми ходами из клетки.</summary>
        public static void FindSteps<TBlocks>(ref PathCellFacts<TBlocks> cells, int3 from, NativeList<PathStep> steps)
            where TBlocks : struct, IBlockReader
        {
            steps.Clear();

            for (int index = 0; index < DIRECTION_COUNT; index++)
                AddStepsToward(ref cells, from, DirectionAt(index), steps);
        }

        private static void AddStepsToward<TBlocks>(ref PathCellFacts<TBlocks> cells, int3 from, int3 direction, NativeList<PathStep> steps)
            where TBlocks : struct, IBlockReader
        {
            int3 next = from + direction;
            bool isDiagonal = direction.x != 0 && direction.z != 0;

            if (cells.HasRoom(next) == false)
            {
                AddRiseIfReachable(ref cells, from, direction, steps);

                return;
            }

            if (isDiagonal && HasCornerRoom(ref cells, from, direction, 0) == false)
                return;

            if (cells.IsSupported(next))
            {
                AddIfEnterable(ref cells, next, PathMove.Walk, FlatLengthOf(direction), steps);

                return;
            }

            AddFallIfLanding(ref cells, next, FlatLengthOf(direction), steps);

            if (isDiagonal == false)
                AddJumpIfClear(ref cells, from, direction, steps);
        }

        /// <remarks>
        /// Поднимается тело в своём столбе, поэтому место над ним проверяется на каждой высоте: потолок над
        /// головой не пускает ни на ступень, ни на стену. Первый свободный верх — тот, на который тело встанет;
        /// если он висит без опоры, подъёма нет.
        /// </remarks>
        private static void AddRiseIfReachable<TBlocks>(ref PathCellFacts<TBlocks> cells, int3 from, int3 direction, NativeList<PathStep> steps)
            where TBlocks : struct, IBlockReader
        {
            PathAgent agent = cells.Agent;
            bool isDiagonal = direction.x != 0 && direction.z != 0;
            int stepBlocks = cells.IsAfloat(from) ? agent.StepBlocks + RISE_FROM_SURFACE : agent.StepBlocks;
            int highestRise = math.max(stepBlocks, agent.HighestRise);

            for (int rise = 1; rise <= highestRise; rise++)
            {
                bool isAboveStep = rise > stepBlocks;
                bool isLiftBlocked = cells.HasRoom(from + Up * rise) == false;

                if (isLiftBlocked || (isAboveStep && isDiagonal))
                    return;

                int3 top = from + direction + Up * rise;

                if (cells.HasRoom(top) == false)
                    continue;

                if (isDiagonal && HasCornerRoom(ref cells, from, direction, rise) == false)
                    return;

                if (cells.IsSupported(top) == false)
                    return;

                float flatLength = FlatLengthOf(direction);
                float length = math.sqrt(flatLength * flatLength + rise * rise);
                PathMove move = RiseMoveOf(agent, rise, stepBlocks);
                AddIfEnterable(ref cells, top, move, length + RiseCostOf(agent, move, rise), steps);

                return;
            }
        }

        /// <remarks>Прыжок на уступ быстрее вскарабкивания: если тело умеет оба и уступ в пределах прыжка — прыгает.</remarks>
        private static PathMove RiseMoveOf(PathAgent agent, int rise, int stepBlocks)
        {
            if (rise <= stepBlocks)
                return PathMove.StepUp;

            bool canJumpThere = agent.CanJumpUp && rise <= agent.JumpUpBlocks;

            return canJumpThere ? PathMove.JumpUp : PathMove.Climb;
        }

        private static float RiseCostOf(PathAgent agent, PathMove move, int rise)
        {
            switch (move)
            {
                case PathMove.StepUp:
                    return agent.Costs.StepUp;

                case PathMove.JumpUp:
                    return agent.Costs.Jump;

                default:
                    return agent.Costs.ClimbPerBlock * rise;
            }
        }

        private static void AddFallIfLanding<TBlocks>(ref PathCellFacts<TBlocks> cells, int3 overEdge, float flatLength, NativeList<PathStep> steps)
            where TBlocks : struct, IBlockReader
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
                AddIfEnterable(ref cells, below, PathMove.Fall, length + agent.Costs.FallPerBlock * drop, steps);

                return;
            }
        }

        /// <remarks>
        /// Над разрывом тело должно пройти на блок выше ступней: дугу прыжка граф не считает, а дальность
        /// у вида и так занижена. Посадка — ближайшая клетка на той же высоте.
        /// </remarks>
        private static void AddJumpIfClear<TBlocks>(ref PathCellFacts<TBlocks> cells, int3 from, int3 direction, NativeList<PathStep> steps)
            where TBlocks : struct, IBlockReader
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

                AddIfEnterable(ref cells, landing, PathMove.Jump, distance + agent.Costs.Jump, steps);

                return;
            }
        }

        private static void AddIfEnterable<TBlocks>(ref PathCellFacts<TBlocks> cells, int3 to, PathMove move, float cost, NativeList<PathStep> steps)
            where TBlocks : struct, IBlockReader
        {
            if (cells.TryGetEntryCost(to, out float entryCost) == false)
                return;

            steps.Add(new PathStep { To = to, Move = move, Cost = cost + entryCost });
        }

        private static bool HasCornerRoom<TBlocks>(ref PathCellFacts<TBlocks> cells, int3 from, int3 direction, int rise)
            where TBlocks : struct, IBlockReader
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

        private static bool HasWater<TBlocks>(in TBlocks blocks, int2 min, int2 max, int y)
            where TBlocks : IBlockReader
        {
            for (int z = min.y; z <= max.y; z++)
            {
                for (int x = min.x; x <= max.x; x++)
                {
                    if (blocks.GetBlock(new int3(x, y, z)) == BlockType.Water)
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
