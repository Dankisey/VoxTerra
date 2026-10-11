using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Navigation
{
    /// <summary>Единый ответ, ведёт ли летуна цель к самому врагу: поиск пути и рулёжка поднимают такую цель одинаково.</summary>
    /// <remarks>Статика — чистое чтение данных, общее для двух систем.</remarks>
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
