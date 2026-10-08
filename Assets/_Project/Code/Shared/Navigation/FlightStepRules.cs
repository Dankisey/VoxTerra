using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Воздушные переходы полной коробкой: над поверхностью и внутри ближнего объёма.</summary>
    /// <remarks>Чистые геометрические правила для Burst; память поверхностей живёт только один поиск.</remarks>
    public static class FlightStepRules
    {
        private const float LINE_CHECK_STEP = 0.1f;
        private const float SHORT_EDGE_LENGTH = 1.75f;
        private const int NO_SURFACE = int.MinValue;

        public static float3 SurfaceFeetOf(int3 cell, PathQuery query)
        {
            float3 feet = PathFootprint.FeetOf(cell, query.Agent.Width);
            feet.y += query.HoverHeight;

            return feet;
        }

        public static float3 AirFeetOf(int3 cell, PathQuery query)
        {
            float3 feet = PathFootprint.FeetOf(cell, query.Agent.Width);
            int3 startCell = PathFootprint.CellOf(query.StartFeet, query.Agent.Width);
            float3 startGridFeet = PathFootprint.FeetOf(startCell, query.Agent.Width);
            feet += query.StartFeet - startGridFeet;

            return feet;
        }

        public static bool TryFindSurface<TBlocks>(
            in TBlocks blocks,
            PathQuery query,
            int3 column,
            int top,
            int depth,
            NativeHashMap<int3, int> surfaces,
            ref FlightSearchBudget budget,
            out int3 surface
        )
            where TBlocks : IBlockReader
        {
            return FindSurface(
                blocks, query, column, top, depth, false, float3.zero, 0f,
                surfaces, ref budget, out surface, out _
            );
        }

        /// <summary>Выбирает верхнюю доступную поверхность; перекрытая крыша не исключает проход под ней.</summary>
        public static bool TryFindReachableSurface<TBlocks>(
            in TBlocks blocks,
            PathQuery query,
            int3 column,
            int top,
            int depth,
            float3 fromFeet,
            float clearance,
            NativeHashMap<int3, int> surfaces,
            ref FlightSearchBudget budget,
            out int3 surface,
            out float3 end
        )
            where TBlocks : IBlockReader
        {
            return FindSurface(
                blocks, query, column, top, depth, true, fromFeet, clearance,
                surfaces, ref budget, out surface, out end
            );
        }

        private static bool FindSurface<TBlocks>(
            in TBlocks blocks,
            PathQuery query,
            int3 column,
            int top,
            int depth,
            bool checksTravel,
            float3 fromFeet,
            float clearance,
            NativeHashMap<int3, int> surfaces,
            ref FlightSearchBudget budget,
            out int3 surface,
            out float3 end
        )
            where TBlocks : IBlockReader
        {
            surface = column;
            end = fromFeet;
            float3 feet = PathFootprint.FeetOf(column, query.Agent.Width);

            for (int below = 0; below <= depth; below++)
            {
                int blockY = top - below - 1;
                int3 key = new int3(column.x, blockY, column.z);

                if (surfaces.TryGetValue(key, out int saved) == false)
                {
                    if (budget.TrySpend() == false)
                        return false;

                    saved = NO_SURFACE;

                    if (HasSurfaceAt(blocks, feet.xz, blockY, query.Agent.Radius))
                    {
                        if (budget.TrySpend() == false)
                            return false;

                        int3 candidate = new int3(column.x, blockY + 1, column.z);
                        bool hasRoom = HasRoom(blocks, query.Agent, SurfaceFeetOf(candidate, query), query.FlightNavigation.GroundClearance);
                        saved = hasRoom ? candidate.y : NO_SURFACE;
                    }

                    surfaces.TryAdd(key, saved);
                }

                if (saved == NO_SURFACE)
                    continue;

                surface.y = saved;

                if (checksTravel == false)
                    return true;

                float3 to = SurfaceFeetOf(surface, query);
                bool isClear = TryTravel(blocks, query.Agent, fromFeet, to, clearance, ref budget, out end);

                if (isClear)
                    return true;

                if (budget.IsLimited)
                    return false;

                end = fromFeet;
            }

            return false;
        }

        public static bool HasRoom<TBlocks>(in TBlocks blocks, PathAgent agent, float3 feet, float groundClearance)
            where TBlocks : IBlockReader
        {
            FlightBlockReader<TBlocks> airBlocks = new FlightBlockReader<TBlocks>(blocks);
            float3 bottom = feet - new float3(0f, groundClearance, 0f);

            return VoxelBox.IsBlocked(airBlocks, bottom, agent.Radius, agent.Height + groundClearance, out _, out _) == false;
        }

        /// <summary>Свободен ли вертикальный ход полной формы от ступней до заданной высоты, с зазором над землёй и водой.</summary>
        public static bool HasVerticalRoom<TBlocks>(in TBlocks blocks, float3 feet, float toHeight, float radius, float height, float groundClearance)
            where TBlocks : IBlockReader
        {
            FlightBlockReader<TBlocks> airBlocks = new FlightBlockReader<TBlocks>(blocks);
            float lowest = math.min(feet.y, toHeight) - groundClearance;
            float highest = math.max(feet.y, toHeight) + height;
            float3 bottom = new float3(feet.x, lowest, feet.z);

            return VoxelBox.IsBlocked(airBlocks, bottom, radius, highest - lowest, out _, out _) == false;
        }

        /// <summary>Подъём выполняется до горизонтали, спуск после неё: движение повторяет эту ломаную.</summary>
        public static bool CanTravel<TBlocks>(
            in TBlocks blocks,
            PathAgent agent,
            float3 from,
            float3 to,
            float groundClearance,
            ref FlightSearchBudget budget
        )
            where TBlocks : IBlockReader
        {
            return TryTravel(blocks, agent, from, to, groundClearance, ref budget, out _);
        }

        public static bool TryTravel<TBlocks>(
            in TBlocks blocks,
            PathAgent agent,
            float3 from,
            float3 to,
            float groundClearance,
            ref FlightSearchBudget budget,
            out float3 end
        )
            where TBlocks : IBlockReader
        {
            float height = math.max(from.y, to.y);
            float3 rise = new float3(from.x, height, from.z);
            float3 across = new float3(to.x, height, to.z);

            end = from;

            if (rise.y > from.y)
            {
                bool reusesRise = budget.TryReuseRise(from, rise.y, groundClearance, out bool isRiseClear, out end);

                if (reusesRise == false)
                {
                    isRiseClear = TryClearLine(blocks, agent, from, rise, groundClearance, ref budget, out end);

                    if (budget.IsLimited == false)
                        budget.RememberRise(from, rise.y, groundClearance, isRiseClear, end);
                }

                if (isRiseClear == false)
                    return false;
            }

            if (TryClearLine(blocks, agent, rise, across, groundClearance, ref budget, out end) == false)
                return false;

            return TryClearLine(blocks, agent, across, to, groundClearance, ref budget, out end);
        }

        public static void FindSurfaceSteps<TBlocks>(
            in TBlocks blocks,
            PathQuery query,
            int3 from,
            NativeHashMap<int3, int> surfaces,
            NativeList<PathStep> steps,
            ref FlightSearchBudget budget
        )
            where TBlocks : IBlockReader
        {
            steps.Clear();
            FlightNavigationSettings settings = query.FlightNavigation;
            float3 fromFeet = SurfaceFeetOf(from, query);

            if (TryFindSurfaceTop(blocks, query, from, ref budget, out int top) == false)
                return;

            int depth = top - from.y + settings.SurfaceDropBlocks;

            for (int index = 0; index < PathStepRules.DIRECTION_COUNT && budget.IsLimited == false; index++)
            {
                int3 column = from + PathStepRules.DirectionAt(index);

                bool hasSurface = TryFindReachableSurface(
                    blocks, query, column, top, depth, fromFeet, settings.GroundClearance,
                    surfaces, ref budget, out int3 next, out _
                );

                if (hasSurface == false)
                    continue;

                float3 nextFeet = SurfaceFeetOf(next, query);
                float distance = math.length(nextFeet.xz - fromFeet.xz) + math.abs(nextFeet.y - fromFeet.y);
                steps.Add(new PathStep { To = next, Move = PathMove.Fly, Cost = distance });
            }
        }

        private static bool TryFindSurfaceTop<TBlocks>(
            in TBlocks blocks,
            PathQuery query,
            int3 from,
            ref FlightSearchBudget budget,
            out int top
        )
            where TBlocks : IBlockReader
        {
            top = from.y;
            float3 feet = SurfaceFeetOf(from, query);
            FlightNavigationSettings settings = query.FlightNavigation;

            // Любое верхнее ребро сперва поднимается в этой колонке. Проверяем общий подъём
            // один раз, чтобы восемь соседей не читали поверхности над перекрывающей крышей.
            // Целые уровни сохраняют последний допустимый уступ даже перед низким потолком.
            for (int rise = 1; rise <= settings.SurfaceRiseBlocks; rise++)
            {
                float3 next = feet + new float3(0f, 1f, 0f);
                bool isClear = TryClearLine(blocks, query.Agent, feet, next, settings.GroundClearance, ref budget, out _);

                if (isClear == false)
                    return budget.IsLimited == false;

                feet = next;
                top++;
            }

            return true;
        }

        public static void FindAirSteps<TBlocks>(
            in TBlocks blocks,
            PathQuery query,
            int3 from,
            int3 minimum,
            int3 maximum,
            NativeList<PathStep> steps,
            ref FlightSearchBudget budget
        )
            where TBlocks : IBlockReader
        {
            steps.Clear();
            float3 fromFeet = AirFeetOf(from, query);
            bool startsAtFeet = math.distancesq(fromFeet, query.StartFeet) <= math.EPSILON;
            float clearance = startsAtFeet ? 0f : query.FlightNavigation.GroundClearance;

            for (int y = -1; y <= 1 && budget.IsLimited == false; y++)
            {
                for (int z = -1; z <= 1 && budget.IsLimited == false; z++)
                {
                    for (int x = -1; x <= 1 && budget.IsLimited == false; x++)
                    {
                        int3 direction = new int3(x, y, z);
                        int3 next = from + direction;
                        bool isInside = math.all(next >= minimum) && math.all(next <= maximum);

                        // Осевой объём связан целиком; прямые диагонали уже проверены быстрым путём.
                        // Шесть рёбер оставляют бюджет на обход препятствия, а не на 26 схожих проб воздуха.
                        bool isAxisStep = math.abs(x) + math.abs(y) + math.abs(z) == 1;

                        if (isAxisStep == false || isInside == false)
                            continue;

                        float3 nextFeet = AirFeetOf(next, query);
                        bool hasRoom = true;

                        // Полная swept-коробка включает конечную форму; дублировать её чтение не нужно.
                        // Только первое ребро допускает старт без зазора, но его конец обязан иметь штатный зазор.
                        if (startsAtFeet)
                        {
                            if (budget.TrySpend() == false)
                                break;

                            hasRoom = HasRoom(blocks, query.Agent, nextFeet, query.FlightNavigation.GroundClearance);
                        }

                        if (hasRoom && CanTravel(blocks, query.Agent, fromFeet, nextFeet, clearance, ref budget))
                        {
                            float distance = math.length(direction.xz) + math.abs(direction.y);
                            steps.Add(new PathStep { To = next, Move = PathMove.Fly, Cost = distance });
                        }
                    }
                }
            }
        }

        private static bool TryClearLine<TBlocks>(
            in TBlocks blocks,
            PathAgent agent,
            float3 from,
            float3 to,
            float groundClearance,
            ref FlightSearchBudget budget,
            out float3 end
        )
            where TBlocks : IBlockReader
        {
            float length = math.distance(from, to);
            end = from;

            if (length <= math.EPSILON)
                return true;

            // Короткое ребро проверяется охватывающей коробкой целиком: это строже цепочки 0.1 м,
            // но одна проверка свободного ребра не расходует десять одинаковых чтений воздуха.
            bool isVertical = math.all(from.xz == to.xz);
            float checkLength = isVertical ? SHORT_EDGE_LENGTH : LINE_CHECK_STEP;
            int checks = length <= SHORT_EDGE_LENGTH ? 1 : (int)math.ceil(length / checkLength);
            FlightBlockReader<TBlocks> airBlocks = new FlightBlockReader<TBlocks>(blocks);
            float3 offset = new float3(0f, groundClearance, 0f);
            float3 previous = from - offset;

            for (int index = 1; index <= checks; index++)
            {
                if (budget.TrySpend() == false)
                    return false;

                float3 feet = math.lerp(from, to, (float)index / checks) - offset;
                bool isBlocked = VoxelBox.IsBlockedBetween(airBlocks, previous, feet, agent.Radius, agent.Height + groundClearance);

                if (isBlocked)
                    return false;

                previous = feet;
                end = feet + offset;
            }

            return true;
        }

        private static bool HasSurfaceAt<TBlocks>(in TBlocks blocks, float2 position, int y, float radius)
            where TBlocks : IBlockReader
        {
            float width = radius - MovementConstants.COLLISION_EPSILON;
            int2 minimum = (int2)math.floor(position - width);
            int2 maximum = (int2)math.ceil(position + width) - 1;

            for (int z = minimum.y; z <= maximum.y; z++)
            {
                for (int x = minimum.x; x <= maximum.x; x++)
                {
                    int3 point = new int3(x, y, z);
                    bool isSurface = blocks.IsSolid(point) || blocks.GetBlock(point) == BlockType.Water;
                    int3 above = point + new int3(0, 1, 0);
                    bool isCovered = blocks.IsSolid(above) || blocks.GetBlock(above) == BlockType.Water;

                    if (isSurface && isCovered == false)
                        return true;
                }
            }

            return false;
        }
    }

    /// <summary>Для добровольного полёта вода так же закрыта, как твёрдый блок.</summary>
    public struct FlightBlockReader<TBlocks> : IBlockReader where TBlocks : IBlockReader
    {
        private TBlocks _blocks;

        public FlightBlockReader(TBlocks blocks)
        {
            _blocks = blocks;
        }

        public BlockType GetBlock(int3 worldPosition)
        {
            return _blocks.GetBlock(worldPosition);
        }

        public bool IsSolid(int3 worldPosition)
        {
            return _blocks.IsSolid(worldPosition) || _blocks.GetBlock(worldPosition) == BlockType.Water;
        }
    }
}
