using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{

    public struct PathQuery
    {
        public PathAgent Agent;

        public float3 StartFeet;

        public float3 GoalFeet;

        public int MaxVisitedNodes;

        public bool RecordsVisitedCells;

        public bool FollowsFlightSurface;
        public bool FollowsLivingTarget;

        public bool IsGoalAtEnemy;

        public float HoverHeight;
        public FlightNavigationSettings FlightNavigation;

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

        public PathQuery WithFlightNavigation(float hoverHeight, FlightNavigationSettings settings, bool followsLivingTarget)
        {
            PathQuery query = this;
            query.FollowsFlightSurface = true;
            query.FollowsLivingTarget = followsLivingTarget;
            query.HoverHeight = hoverHeight;
            query.FlightNavigation = settings;

            return query;
        }

        public PathQuery WithGoalAtEnemy()
        {
            PathQuery query = this;
            query.IsGoalAtEnemy = true;

            return query;
        }
    }
}
