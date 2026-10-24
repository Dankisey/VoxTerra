using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Navigation
{

    public sealed class FlightGoalRules
    {
        public bool IsGoalAtEnemy(GameEntity mob, float3 goal, float repathDistance)
        {
            if (mob.hasMobTarget == false)
                return false;

            return math.distance(goal, mob.mobTarget.LastSeenPosition) <= repathDistance;
        }
    }
}
