using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Что искать: кто идёт, откуда, куда и сколько клеток можно просмотреть.</summary>
    public struct PathQuery
    {
        public PathAgent Agent;

        public float3 StartFeet;

        public float3 GoalFeet;

        /// <summary>Бюджет клеток A* или проверок коротких отрезков воздушного хода.</summary>
        public int MaxVisitedNodes;

        /// <summary>Записывать просмотренные клетки — для отладки, в игре не нужно.</summary>
        public bool RecordsVisitedCells;

        /// <summary>Летящее тело сначала ищет свободный ход к заданной высоте, без опоры.</summary>
        public bool IsFlying;

        public float FlightHeight;

        public static PathQuery Create(PathAgent agent, float3 startFeet, float3 goalFeet, int maxVisitedNodes)
        {
            return new PathQuery
            {
                Agent = agent,
                StartFeet = startFeet,
                GoalFeet = goalFeet,
                MaxVisitedNodes = maxVisitedNodes
            };
        }

        public PathQuery WithVisitedCellsRecorded()
        {
            PathQuery query = this;
            query.RecordsVisitedCells = true;

            return query;
        }

        public PathQuery WithFlight(float height)
        {
            PathQuery query = this;
            query.IsFlying = true;
            query.FlightHeight = height;

            return query;
        }
    }
}
