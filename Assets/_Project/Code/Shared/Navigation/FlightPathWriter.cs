using _Project.Code.Shared.World;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>
    /// Записывает проверенный воздушный маршрут прямыми наклонными отрезками там, где прямая свободна,
    /// и ломаной «подъём → горизонталь → спуск» там, где нет.
    /// </summary>
    /// <remarks>
    /// Соседние точки маршрута уже проверены прямой или ломаной, поэтому пара всегда проходима. Прямая
    /// через несколько точек принимается, только если вся коробка тела проходит её с зазором и, над
    /// поверхностью, она нигде не ниже пропущенных точек: те стоят на высоте опора + зависание.
    /// </remarks>
    public static class FlightPathWriter
    {
        private const float FLOOR_TOLERANCE = 0.001f;

        public static void Write<TBlocks>(in TBlocks blocks, in FlightPathPlan plan, ref FlightSearchBudget budget, NativeList<PathWaypoint> waypoints)
            where TBlocks : IBlockReader
        {
            waypoints.Clear();
            NativeList<float3> points = plan.Points;

            if (points.Length == 0)
                return;

            Add(points[0], waypoints);
            int anchor = 0;
            int last = points.Length - 1;

            // Соседнюю пару проверяет отдельный бюджет без предела: одна из них бывает проверена только прямой,
            // и запасная ломаная для неё не доказана. Пары коротки, их сумма — длина маршрута.
            FlightSearchBudget neighbourBudget = new FlightSearchBudget { Limit = int.MaxValue };

            while (anchor < last)
            {
                int next = FarthestStraightFrom(blocks, plan, anchor, ref budget);
                bool isStraight = next > anchor + 1 || IsStraight(blocks, plan, anchor, next, ref neighbourBudget);

                if (isStraight)
                    Add(points[next], waypoints);
                else
                    AddLeg(points[next], waypoints);

                anchor = next;
            }
        }

        /// <summary>Ломаная к точке: подъём до горизонтали, горизонталь, спуск после неё.</summary>
        public static void AddLeg(float3 to, NativeList<PathWaypoint> waypoints)
        {
            float3 from = waypoints[waypoints.Length - 1].Feet;
            float height = math.max(from.y, to.y);
            Add(new float3(from.x, height, from.z), waypoints);
            Add(new float3(to.x, height, to.z), waypoints);
            Add(to, waypoints);
        }

        /// <remarks>
        /// Дальняя точка проверяется первой: в открытом воздухе весь маршрут — одна прямая. Иначе граница
        /// ищется делением пополам; найденная прямая свободна, хоть и не обязательно самая длинная.
        /// </remarks>
        private static int FarthestStraightFrom<TBlocks>(in TBlocks blocks, in FlightPathPlan plan, int anchor, ref FlightSearchBudget budget)
            where TBlocks : IBlockReader
        {
            int last = plan.Points.Length - 1;
            int reached = anchor + 1;
            bool isLastNext = reached == last;

            if (isLastNext || IsStraight(blocks, plan, anchor, last, ref budget))
                return last;

            int blocked = last;

            while (blocked - reached > 1)
            {
                int middle = (reached + blocked) / 2;

                if (IsStraight(blocks, plan, anchor, middle, ref budget))
                    reached = middle;
                else
                    blocked = middle;
            }

            return reached;
        }

        private static bool IsStraight<TBlocks>(in TBlocks blocks, in FlightPathPlan plan, int from, int to, ref FlightSearchBudget budget)
            where TBlocks : IBlockReader
        {
            if (plan.KeepsAboveFloor && IsBelowSkippedPoints(plan.Points, from, to))
                return false;

            bool isFirstStep = from == 0 && to == 1;
            float clearance = isFirstStep ? plan.StartClearance : plan.Clearance;

            return FlightStepRules.TryTravelStraight(blocks, plan.Agent, plan.Points[from], plan.Points[to], clearance, ref budget, out _);
        }

        private static bool IsBelowSkippedPoints(NativeList<float3> points, int from, int to)
        {
            float3 start = points[from];
            float3 end = points[to];
            float2 flat = end.xz - start.xz;
            float flatLengthSquared = math.lengthsq(flat);

            for (int index = from + 1; index < to; index++)
            {
                float3 point = points[index];
                float share = flatLengthSquared > math.EPSILON ? math.saturate(math.dot(point.xz - start.xz, flat) / flatLengthSquared) : 0f;
                float lineHeight = math.lerp(start.y, end.y, share);

                if (lineHeight < point.y - FLOOR_TOLERANCE)
                    return true;
            }

            return false;
        }

        private static void Add(float3 feet, NativeList<PathWaypoint> waypoints)
        {
            bool repeatsPrevious = waypoints.Length > 0 && math.distancesq(waypoints[waypoints.Length - 1].Feet, feet) <= math.EPSILON;

            if (repeatsPrevious == false)
                waypoints.Add(new PathWaypoint { Feet = feet, Move = PathMove.Fly });
        }
    }

    /// <summary>Проверенные точки воздушного маршрута и то, как проверять прямые между ними.</summary>
    public struct FlightPathPlan
    {
        /// <summary>Первая — ступни на старте; соседние точки связаны проверенной ломаной.</summary>
        public NativeList<float3> Points;

        public PathAgent Agent;

        public float Clearance;

        /// <summary>Зазор первого шага от старта: тело, стоящее ниже штатного зазора, взлетает без него. Дальние прямые от старта — со штатным.</summary>
        public float StartClearance;

        /// <summary>Прямая над поверхностью не опускается ниже пропущенных точек.</summary>
        public bool KeepsAboveFloor;
    }
}
