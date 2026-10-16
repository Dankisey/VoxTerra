using _Project.Code.Shared.Navigation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    /// <summary>Высота воздушной цели и свободный вертикальный ход.</summary>
    public sealed class MobFlightGeometry
    {
        private const float FLYING_LEVEL_HEIGHT = float.PositiveInfinity;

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

            float flatDistance = math.length(MobPathMath.Flat(waypoints[index].Feet - input.Position));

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
            if (input.HasFlight == false)
                return MobPathMath.GROUND_LEVEL_HEIGHT;

            bool usesFixedHeightPath = input.HasPath && input.Waypoints != null
                && input.Waypoints.Length > 0 && input.Waypoints[0].Move != PathMove.Fly;

            return usesFixedHeightPath ? FLYING_LEVEL_HEIGHT : input.Species.FlightNavigation.LevelTolerance;
        }

        private bool HasVerticalRoom(in MobSteeringInput input, float toHeight)
        {
            float radius = input.Radius;
            float height = input.Height;
            float clearance = input.Species.FlightNavigation.GroundClearance;

            return FlightStepRules.HasVerticalRoom(input.World, input.Position, toHeight, radius, height, clearance);
        }

        private bool IsVerticalLeg(PathWaypoint from, PathWaypoint to)
        {
            bool isFlight = from.Move == PathMove.Fly && to.Move == PathMove.Fly;
            bool isOverOnePoint = math.lengthsq(MobPathMath.Flat(to.Feet - from.Feet)) <= math.EPSILON;
            bool changesHeight = math.abs(to.Feet.y - from.Feet.y) > math.EPSILON;

            return isFlight && isOverOnePoint && changesHeight;
        }

    }
}
