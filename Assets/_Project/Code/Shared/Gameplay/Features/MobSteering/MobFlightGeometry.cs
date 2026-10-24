using _Project.Code.Shared.Navigation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    public sealed class MobFlightGeometry
    {
        private const float HEIGHT_LOOK_AHEAD = 1f;
        private const float FULL_SPEED_SHARE = 1f;
        private readonly MobPathMath _mobPathMath;

        public MobFlightGeometry(MobPathMath mobPathMathDependency)
        {
            _mobPathMath = mobPathMathDependency;
        }

        public bool IsBesideVerticalLeg(in MobSteeringInput input, PathWaypoint[] waypoints, int index, float flatDistance)
        {
            float verticalReach = math.max(MobPathMath.WAYPOINT_REACH, input.Species.PersonalSpaceRadius);
            bool isFlightPoint = input.HasFlight && waypoints[index].Move == PathMove.Fly;

            if (isFlightPoint == false || flatDistance > verticalReach)
                return false;

            bool endsVerticalLeg = index > 0 && IsVerticalLeg(waypoints[index - 1], waypoints[index]);

            if (endsVerticalLeg)
                return true;

            bool startsVerticalLeg = index + 1 < waypoints.Length && IsVerticalLeg(waypoints[index], waypoints[index + 1]);

            return startsVerticalLeg && HasVerticalRoom(input, waypoints[index + 1].Feet.y);
        }

        public bool IsOverVerticalLeg(in MobSteeringInput input, PathWaypoint[] waypoints, int index)
        {
            bool isFlightPoint = input.HasFlight && waypoints[index].Move == PathMove.Fly;

            if (isFlightPoint == false || IsVerticalLeg(waypoints[index - 1], waypoints[index]) == false)
                return false;

            float flatDistance = math.length(_mobPathMath.Flat(waypoints[index].Feet - input.Position));

            return flatDistance <= MobPathMath.WAYPOINT_REACH && HasVerticalRoom(input, waypoints[index].Feet.y);
        }

        public float GoalHeightOf(in MobSteeringInput input)
        {
            if (input.HasFlight == false)
                return input.GoalPoint.y;

            if (input.HasLivingTarget)
                return input.IsGoalAtEnemy ? input.GoalPoint.y + input.Species.FlightNavigation.GoalHeightOffset : input.GoalPoint.y;

            bool hasEnd = input.HasPath && input.Waypoints != null && input.Waypoints.Length > 0;

            return hasEnd ? input.Waypoints[input.Waypoints.Length - 1].Feet.y : input.FlightTargetHeight;
        }

        public float LevelHeightOf(in MobSteeringInput input)
        {
            return input.HasFlight ? input.Species.FlightNavigation.LevelTolerance : MobPathMath.GROUND_LEVEL_HEIGHT;
        }

        // A distant endpoint would pull descending bodies below the checked slope.
        public float HeightAlongLeg(in MobSteeringInput input, PathWaypoint[] waypoints, int index)
        {
            float3 from = waypoints[index - 1].Feet;
            float3 to = waypoints[index].Feet;
            float3 leg = _mobPathMath.Flat(to - from);
            float length = math.length(leg);

            if (length <= HEIGHT_LOOK_AHEAD)
                return to.y;

            float travelled = math.dot(_mobPathMath.Flat(input.Position - from), leg / length) + HEIGHT_LOOK_AHEAD;

            return math.lerp(from.y, to.y, math.saturate(travelled / length));
        }

        public float SpeedShareAlongLeg(in MobSteeringInput input, PathWaypoint[] waypoints, int index)
        {
            float3 from = waypoints[index - 1].Feet;
            float3 to = waypoints[index].Feet;
            float length = math.length(_mobPathMath.Flat(to - from));
            float rise = math.abs(to.y - from.y);
            float neededVerticalSpeed = rise / math.max(length, math.EPSILON) * input.MoveSpeed;

            if (neededVerticalSpeed <= input.FlightVerticalSpeed)
                return FULL_SPEED_SHARE;

            return input.FlightVerticalSpeed / neededVerticalSpeed;
        }

        private bool HasVerticalRoom(in MobSteeringInput input, float toHeight)
        {
            float radius = input.Radius;
            float height = input.Height;
            float clearance = input.Species.FlightNavigation.GroundClearance;

            return default(FlightStepRules).HasVerticalRoom(input.World, input.Position, toHeight, radius, height, clearance);
        }

        // Treat tiny horizontal shifts as vertical to avoid turning on normalized leftovers.
        private bool IsVerticalLeg(PathWaypoint from, PathWaypoint to)
        {
            bool isFlight = from.Move == PathMove.Fly && to.Move == PathMove.Fly;
            bool isOverOnePoint = math.length(_mobPathMath.Flat(to.Feet - from.Feet)) <= MobPathMath.WAYPOINT_REACH;
            bool changesHeight = math.abs(to.Feet.y - from.Feet.y) > math.EPSILON;

            return isFlight && isOverOnePoint && changesHeight;
        }

    }
}
