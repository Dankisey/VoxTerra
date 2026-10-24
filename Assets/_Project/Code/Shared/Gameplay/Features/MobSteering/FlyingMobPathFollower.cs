using _Project.Code.Shared.Navigation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    public sealed class FlyingMobPathFollower
    {
        private const float PARTIAL_FLIGHT_END_REACH = 0.01f;
        private const float FULL_SPEED_SHARE = 1f;
        private readonly MobPathProgress _progress;
        private readonly MobFlightGeometry _flight;
        private readonly MobPathMath _mobPathMath;

        public FlyingMobPathFollower(MobPathProgress progress, MobFlightGeometry flight, MobPathMath mobPathMathDependency)
        {
            _mobPathMath = mobPathMathDependency;
            _progress = progress;
            _flight = flight;
        }

        public bool TryFollow(
            in MobSteeringInput input,
            ref MobSteeringResult result,
            out float3 heading,
            out bool needsRunUp,
            out float maxSpeedShare
        )
        {
            heading = float3.zero;
            needsRunUp = false;
            maxSpeedShare = FULL_SPEED_SHARE;

            if (input.HasPath == false || input.Waypoints == null || input.Waypoints.Length == 0)
                return false;

            float3 position = input.Position;
            bool isPartialFlight = input.PathReachesGoal == false && input.PathFailure == PathFailure.NodeLimit;
            float endReach = isPartialFlight ? PARTIAL_FLIGHT_END_REACH : MobPathMath.WAYPOINT_REACH;
            _progress.Advance(input, _flight.LevelHeightOf(input), endReach, ref result);

            if (result.WaypointIndex >= input.Waypoints.Length)
            {
                if (input.PathReachesGoal == false)
                {
                    if (input.PathFailure == PathFailure.NodeLimit)
                        return false;

                    result.IsArrived = true;
                    _progress.ResetProgress(input, ref result);

                    return false;
                }

                float3 towardsGoal = _mobPathMath.Flat(input.GoalPoint - position);
                float flatDistance = math.length(towardsGoal);
                bool isWithinStop = flatDistance <= input.GoalStopDistance;
                bool isFlightAtGoalHeight = math.abs(_flight.GoalHeightOf(input) - position.y) <= input.Species.FlightNavigation.LevelTolerance;

                if (isWithinStop && isFlightAtGoalHeight)
                {
                    result.IsArrived = true;
                    _progress.ResetProgress(input, ref result);

                    return false;
                }

                // Normalizing tiny horizontal leftovers would turn a vertically moving body each tick.
                bool holdsAboveGoal = isFlightAtGoalHeight == false && flatDistance <= math.max(input.GoalStopDistance, MobPathMath.WAYPOINT_REACH);

                if (isWithinStop || holdsAboveGoal)
                    return false;

                heading = math.normalizesafe(towardsGoal);

                return true;
            }

            int index = result.WaypointIndex;
            float3 aim = _progress.AimAlongPath(input, input.Waypoints, index);

            bool followsLeg = math.all(aim == input.Waypoints[index].Feet);

            if (input.Waypoints[index].Move == PathMove.Fly)
            {
                result.ChangesFlightHeight = true;
                result.FlightHeight = followsLeg ? _flight.HeightAlongLeg(input, input.Waypoints, index) : aim.y;
                maxSpeedShare = followsLeg ? _flight.SpeedShareAlongLeg(input, input.Waypoints, index) : FULL_SPEED_SHARE;
            }

            bool isOverVerticalLeg = _flight.IsOverVerticalLeg(input, input.Waypoints, index);
            heading = isOverVerticalLeg ? float3.zero : math.normalizesafe(_mobPathMath.Flat(aim - position));
            needsRunUp = _progress.IsJumpAhead(input.Waypoints, index) && _progress.IsAtTakeoffLevel(input, input.Waypoints, index);
            _progress.RequestJumpAtTakeoff(input, input.Waypoints, index, ref result);

            return true;
        }

    }
}
