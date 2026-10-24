using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    public sealed class GroundMobPathFollower
    {
        private readonly MobPathProgress _progress;
        private readonly MobPathMath _mobPathMath;

        public GroundMobPathFollower(MobPathProgress progress, MobPathMath mobPathMathDependency)
        {
            _mobPathMath = mobPathMathDependency;
            _progress = progress;
        }

        public bool TryFollow(
            in MobSteeringInput input,
            ref MobSteeringResult result,
            out float3 heading,
            out bool needsRunUp
        )
        {
            heading = float3.zero;
            needsRunUp = false;

            if (input.HasPath == false || input.Waypoints == null || input.Waypoints.Length == 0)
                return false;

            float3 position = input.Position;
            float endReach = MobPathMath.WAYPOINT_REACH;
            _progress.Advance(input, MobPathMath.GROUND_LEVEL_HEIGHT, endReach, ref result);

            if (result.WaypointIndex >= input.Waypoints.Length)
            {
                if (input.PathReachesGoal == false)
                {
                    result.IsArrived = true;
                    _progress.ResetProgress(input, ref result);

                    return false;
                }

                float3 towardsGoal = _mobPathMath.Flat(input.GoalPoint - position);
                float flatDistance = math.length(towardsGoal);
                bool isWithinStop = flatDistance <= input.GoalStopDistance;

                if (isWithinStop)
                {
                    result.IsArrived = true;
                    _progress.ResetProgress(input, ref result);

                    return false;
                }

                heading = math.normalizesafe(towardsGoal);

                return true;
            }

            int index = result.WaypointIndex;
            float3 aim = _progress.AimAlongPath(input, input.Waypoints, index);

            heading = math.normalizesafe(_mobPathMath.Flat(aim - position));
            needsRunUp = _progress.IsJumpAhead(input.Waypoints, index) && _progress.IsAtTakeoffLevel(input, input.Waypoints, index);
            _progress.RequestJumpAtTakeoff(input, input.Waypoints, index, ref result);

            return true;
        }

    }
}
