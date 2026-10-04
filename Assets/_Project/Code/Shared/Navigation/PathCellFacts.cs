using System.Collections.Generic;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Ответы мира о клетках, запомненные на время одного поиска.</summary>
    /// <remarks>
    /// Соседние клетки спрашивают об одной и той же клетке до восьми раз, а вода вокруг неё — это два
    /// десятка чтений блоков. Память живёт один поиск и стирается перед следующим, поэтому правка блока
    /// между поисками ничего не ломает: постоянного кэша проходимости нет.
    /// </remarks>
    public sealed class PathCellFacts
    {
        private readonly Dictionary<int3, Facts> _facts = new Dictionary<int3, Facts>();

        private IWorld _world;

        public PathAgent Agent { get; private set; }

        public void Begin(IWorld world, PathAgent agent)
        {
            _facts.Clear();
            _world = world;
            Agent = agent;
        }

        public bool IsStandable(int3 cell)
        {
            return HasRoom(cell) && IsSupported(cell);
        }

        public bool HasRoom(int3 cell)
        {
            Facts facts = FactsOf(cell);

            if ((facts.Known & Known.Room) == 0)
            {
                facts.HasRoom = PathStepRules.HasRoom(_world, Agent, cell);
                facts.Known |= Known.Room;
                _facts[cell] = facts;
            }

            return facts.HasRoom;
        }

        public bool IsSupported(int3 cell)
        {
            Facts facts = FactsOf(cell);

            if ((facts.Known & Known.Support) == 0)
            {
                facts.IsSupported = PathStepRules.IsSupported(_world, Agent, cell);
                facts.Known |= Known.Support;
                _facts[cell] = facts;
            }

            return facts.IsSupported;
        }

        /// <summary>Надбавка за клетку; <c>false</c> — виду туда нельзя.</summary>
        public bool TryGetEntryCost(int3 cell, out float cost)
        {
            Facts facts = FactsOf(cell);

            if ((facts.Known & Known.Cost) == 0)
            {
                PathStepRules.TryGetEntryCost(_world, Agent, cell, out facts.EntryCost);
                facts.Known |= Known.Cost;
                _facts[cell] = facts;
            }

            cost = facts.EntryCost;

            return cost >= 0f;
        }

        private Facts FactsOf(int3 cell)
        {
            return _facts.TryGetValue(cell, out Facts facts) ? facts : default(Facts);
        }

        [System.Flags]
        private enum Known : byte
        {
            Room = 1,
            Support = 2,
            Cost = 4
        }

        private struct Facts
        {
            public Known Known;
            public bool HasRoom;
            public bool IsSupported;
            public float EntryCost;
        }
    }
}
