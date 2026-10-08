using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Navigation
{
    /// <summary>Единый ответ, ведёт ли летуна цель к самому врагу: поиск пути и рулёжка поднимают такую цель одинаково.</summary>
    /// <remarks>
    /// Статика — чистое чтение данных, общее для двух систем. Надбавка тела (<c>GoalHeightOffset</c>) нужна только точке
    /// у ступней врага; цель ожидания уже несёт свою высоту, и надбавка к ней поднимала мышь с каждым новым путём
    /// (отзыв 2026-10-07). Сравнение — как у достижимости в решении: с запомненной точкой врага в пределах
    /// <c>MobSettings.RepathDistance</c>; решение пишет цель и эту точку из одного снимка.
    /// </remarks>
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
