using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    public sealed class MobPathProgress
    {
        private const int FIRST_STEP = 1;
        private const float TAKEOFF_REACH = 0.4f;
        private const float WAY_CHECK_DISTANCE = 1f;
        private const float WAY_CHECK_STEP = 0.1f;
        private readonly MobFlightGeometry _flight;
        private readonly MobPathMath _mobPathMath;

        public MobPathProgress(MobFlightGeometry flight, MobPathMath mobPathMathDependency)
        {
            _mobPathMath = mobPathMathDependency;
            _flight = flight;
        }

        public void Advance(in MobSteeringInput input, float levelHeight, float endReach, ref MobSteeringResult result)
        {
            if (input.PathFoundAtTick != result.PathFoundAtTick)
            {
                result.PathFoundAtTick = input.PathFoundAtTick;
                result.WaypointIndex = FIRST_STEP;
            }

            result.WaypointIndex = PassedWaypointsFrom(input, input.Waypoints, result.WaypointIndex, levelHeight, endReach);
        }

        public float3 AimAlongPath(in MobSteeringInput input, PathWaypoint[] waypoints, int index)
        {
            PathWaypoint next = waypoints[index];
            PathWaypoint passed = waypoints[index - 1];
            float3 position = input.Position;
            float levelHeight = input.HasFlight ? input.Species.FlightNavigation.LevelTolerance : MobPathMath.GROUND_LEVEL_HEIGHT;
            bool isPassedOnOurLevel = math.abs(passed.Feet.y - position.y) <= levelHeight;
            bool walksAroundCorner = next.Move == PathMove.Walk && input.IsGrounded && input.IsSteppingUp == false && input.HasFlight == false;
            bool fliesAroundCorner = next.Move == PathMove.Fly && input.HasFlight;
            bool canCatchOnCorner = (walksAroundCorner || fliesAroundCorner) && isPassedOnOurLevel;
            float radius = input.Radius;
            float height = input.Height;

            if (canCatchOnCorner == false || IsWayClear(input, position, next.Feet, radius, height))
                return next.Feet;

            return passed.Feet;
        }

        public void RequestJumpAtTakeoff(in MobSteeringInput input, PathWaypoint[] waypoints, int index, ref MobSteeringResult result)
        {
            bool canTakeOff = IsJumpAhead(waypoints, index) && input.IsGrounded && IsAtTakeoffLevel(input, waypoints, index);

            if (canTakeOff == false)
                return;

            float distanceToTakeoff = math.length(_mobPathMath.Flat(waypoints[index - 1].Feet - input.Position));

            if (distanceToTakeoff <= TAKEOFF_REACH)
                result.RequestsJump = true;
        }

        public bool IsJumpAhead(PathWaypoint[] waypoints, int index)
        {
            if (index <= 0)
                return false;

            PathMove move = waypoints[index].Move;

            return move == PathMove.Jump || move == PathMove.JumpUp;
        }

        public bool IsAtTakeoffLevel(in MobSteeringInput input, PathWaypoint[] waypoints, int index)
        {
            float takeoffHeight = waypoints[index - 1].Feet.y;
            bool isOnTakeoffLevel = math.abs(input.Position.y - takeoffHeight) <= MobPathMath.GROUND_LEVEL_HEIGHT;

            return isOnTakeoffLevel || input.IsGrounded == false;
        }

        public void ResetProgress(in MobSteeringInput input, ref MobSteeringResult result)
        {
            result.ProgressPosition = input.Position;
            result.ProgressTick = input.Tick;
        }

        private bool IsWayClear(in MobSteeringInput input, float3 position, float3 target, float radius, float height)
        {
            float3 towardsTarget = _mobPathMath.Flat(target - position);
            float distance = math.min(math.length(towardsTarget), WAY_CHECK_DISTANCE);
            float3 direction = math.normalizesafe(towardsTarget);
            int checks = (int)math.ceil(distance / WAY_CHECK_STEP);

            for (int check = 1; check <= checks; check++)
            {
                float travelled = math.min(check * WAY_CHECK_STEP, distance);
                float3 point = position + direction * travelled;

                if (default(VoxelBox).IsBlocked(input.World, point, radius, height, out _, out _))
                    return false;
            }

            return true;
        }

        private int PassedWaypointsFrom(
            in MobSteeringInput input,
            PathWaypoint[] waypoints,
            int index,
            float levelHeight,
            float endReach
        )
        {
            float3 position = input.Position;

            while (index < waypoints.Length)
            {
                float3 feet = waypoints[index].Feet;
                bool isLevel = math.abs(feet.y - position.y) <= levelHeight;
                float reach = index == waypoints.Length - 1 ? endReach : MobPathMath.WAYPOINT_REACH;
                float flatDistance = math.length(_mobPathMath.Flat(feet - position));
                bool isNear = flatDistance <= reach;
                bool isStraight = waypoints[index].Move == PathMove.Walk || waypoints[index].Move == PathMove.Fly;
                bool isBehind = isStraight && IsPast(waypoints, index, position);
                bool isBesideVerticalLeg = _flight.IsBesideVerticalLeg(input, waypoints, index, flatDistance);
                bool isPassed = isLevel && (isNear || isBehind || isBesideVerticalLeg);

                if (isPassed == false)
                    break;

                index++;
            }

            return index;
        }

        private bool IsPast(PathWaypoint[] waypoints, int index, float3 position)
        {
            float3 segment = _mobPathMath.Flat(waypoints[index].Feet - waypoints[index - 1].Feet);
            float3 beyond = _mobPathMath.Flat(position - waypoints[index].Feet);

            return math.dot(segment, beyond) > 0f;
        }

    }
}
