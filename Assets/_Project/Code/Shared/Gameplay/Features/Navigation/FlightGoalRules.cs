using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Navigation
{

    public static class FlightGoalRules
    {
        public static bool IsGoalAtEnemy(GameEntity mob, float3 goal, float repathDistance)
        {
            if (mob.hasMobTarget == false)
                return false;

            return math.distance(goal, mob.mobTarget.LastSeenPosition) <= repathDistance;
        }
    }
}
