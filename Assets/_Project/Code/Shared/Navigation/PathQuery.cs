using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Что искать: кто идёт, откуда, куда и сколько клеток можно просмотреть.</summary>
    public struct PathQuery
    {
        public PathAgent Agent;

        public float3 StartFeet;

        public float3 GoalFeet;

        /// <summary>Сколько клеток поиск может просмотреть, прежде чем сдаться.</summary>
        public int MaxVisitedNodes;

        /// <summary>Записывать просмотренные клетки — для отладки, в игре не нужно.</summary>
        public bool RecordsVisitedCells;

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
    }
}
