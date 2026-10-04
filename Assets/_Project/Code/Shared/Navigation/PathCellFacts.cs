using _Project.Code.Shared.World;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Ответы мира о клетках, запомненные на время одного поиска.</summary>
    /// <remarks>
    /// В учебном A* проходимость клетки — одно чтение готовой сетки. Готовой сетки у нас нет: её пришлось бы
    /// пересчитывать на каждую правку блока. Поэтому о клетке спрашивается мир — коробка тела, опора и вода
    /// вокруг, до двух десятков чтений блоков, — а соседи спрашивают об одной клетке до восьми раз. Эта память
    /// и есть такая сетка, но только для области одного поиска; перед следующим она стирается.
    ///
    /// Если граф держит кэш клеток для этого телосложения (<see cref="WithCache"/>), ответ берётся оттуда
    /// одним чтением, а память поиска не нужна. Кэша нет — чанк не построен или телосложение не заведено —
    /// клетка считается как раньше.
    /// </remarks>
    public struct PathCellFacts<TBlocks>
        where TBlocks : struct, IBlockReader
    {
        private const int NO_BODY_CLASS = -1;

        private readonly TBlocks _blocks;
        private NativeHashMap<int3, PathCellFact> _facts;
        private PathGraphView _cache;
        private int _bodyClassIndex;

        public PathCellFacts(TBlocks blocks, PathAgent agent, NativeHashMap<int3, PathCellFact> facts)
        {
            _blocks = blocks;
            _facts = facts;
            _cache = default(PathGraphView);
            _bodyClassIndex = NO_BODY_CLASS;
            Agent = agent;
        }

        public PathAgent Agent { get; }

        /// <summary>Те же ответы, но из кэша графа для телосложения с этим номером, где он есть.</summary>
        public PathCellFacts<TBlocks> WithCache(PathGraphView cache, int bodyClassIndex)
        {
            PathCellFacts<TBlocks> facts = this;
            facts._cache = cache;
            facts._bodyClassIndex = bodyClassIndex;

            return facts;
        }

        public bool IsStandable(int3 cell)
        {
            return HasRoom(cell) && IsSupported(cell);
        }

        public bool HasRoom(int3 cell)
        {
            if (TryGetCachedFlags(cell, out byte flags))
                return (flags & PathCellFlags.ROOM) != 0;

            PathCellFact fact = FactOf(cell);

            if ((fact.Known & PathCellFact.ROOM) == 0)
            {
                fact.HasRoom = PathStepRules.HasRoom(_blocks, Agent, cell);
                fact.Known |= PathCellFact.ROOM;
                _facts[cell] = fact;
            }

            return fact.HasRoom;
        }

        public bool IsSupported(int3 cell)
        {
            if (TryGetCachedFlags(cell, out byte flags))
                return (flags & PathCellFlags.SUPPORT) != 0;

            PathCellFact fact = FactOf(cell);

            if ((fact.Known & PathCellFact.SUPPORT) == 0)
            {
                fact.IsSupported = PathStepRules.IsSupported(_blocks, Agent, cell);
                fact.Known |= PathCellFact.SUPPORT;
                _facts[cell] = fact;
            }

            return fact.IsSupported;
        }

        /// <summary>Надбавка за клетку; <c>false</c> — виду туда нельзя.</summary>
        public bool TryGetEntryCost(int3 cell, out float cost)
        {
            if (TryGetCachedFlags(cell, out byte flags))
            {
                cost = PathCellFlags.EntryCostOf(flags, Agent);

                return cost >= 0f;
            }

            PathCellFact fact = FactOf(cell);

            if ((fact.Known & PathCellFact.COST) == 0)
            {
                PathStepRules.TryGetEntryCost(_blocks, Agent, cell, out fact.EntryCost);
                fact.Known |= PathCellFact.COST;
                _facts[cell] = fact;
            }

            cost = fact.EntryCost;

            return cost >= 0f;
        }

        private bool TryGetCachedFlags(int3 cell, out byte flags)
        {
            flags = 0;

            return _bodyClassIndex != NO_BODY_CLASS && _cache.TryGetBodyFlags(_bodyClassIndex, cell, out flags);
        }

        private PathCellFact FactOf(int3 cell)
        {
            return _facts.TryGetValue(cell, out PathCellFact fact) ? fact : default(PathCellFact);
        }
    }

    /// <summary>Что уже известно о клетке за этот поиск.</summary>
    public struct PathCellFact
    {
        public const byte ROOM = 1;
        public const byte SUPPORT = 2;
        public const byte COST = 4;

        /// <summary>Какие ответы уже получены, флагами выше.</summary>
        public byte Known;

        public bool HasRoom;
        public bool IsSupported;
        public float EntryCost;
    }
}
