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
    /// </remarks>
    public struct PathCellFacts<TBlocks>
        where TBlocks : struct, IBlockReader
    {
        private readonly TBlocks _blocks;
        private NativeHashMap<int3, PathCellFact> _facts;

        public PathCellFacts(TBlocks blocks, PathAgent agent, NativeHashMap<int3, PathCellFact> facts)
        {
            _blocks = blocks;
            _facts = facts;
            Agent = agent;
        }

        public PathAgent Agent { get; }

        public TBlocks Blocks => _blocks;

        public bool IsStandable(int3 cell)
        {
            return HasRoom(cell) && IsSupported(cell);
        }

        public bool HasRoom(int3 cell)
        {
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
            PathCellFact fact = FactOf(cell);

            if ((fact.Known & PathCellFact.SUPPORT) == 0)
            {
                fact.IsSupported = PathStepRules.IsSupported(_blocks, Agent, cell);
                fact.Known |= PathCellFact.SUPPORT;
                _facts[cell] = fact;
            }

            return fact.IsSupported;
        }

        /// <summary>Пловец держится здесь на поверхности воды. Без памяти: это два чтения блока.</summary>
        public bool IsAfloat(int3 cell)
        {
            return PathStepRules.IsAfloat(_blocks, Agent, cell);
        }

        /// <summary>Надбавка за клетку; <c>false</c> — виду туда нельзя.</summary>
        public bool TryGetEntryCost(int3 cell, out float cost)
        {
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
