using _Project.Code.Shared.World;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{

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

        public static void AddLeg(float3 to, NativeList<PathWaypoint> waypoints)
        {
            float3 from = waypoints[waypoints.Length - 1].Feet;
            float height = math.max(from.y, to.y);
            Add(new float3(from.x, height, from.z), waypoints);
            Add(new float3(to.x, height, to.z), waypoints);
            Add(to, waypoints);
        }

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

    public struct FlightPathPlan
    {

        public NativeList<float3> Points;

        public PathAgent Agent;

        public float Clearance;

        public float StartClearance;

        public bool KeepsAboveFloor;
    }
}
