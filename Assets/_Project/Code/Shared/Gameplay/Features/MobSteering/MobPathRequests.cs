using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    /// <summary>Повторный поиск пути и отметки продвижения.</summary>
    public sealed class MobPathRequests
    {
        private readonly MobFlightGeometry _flight;

        public MobPathRequests(MobFlightGeometry flight)
        {
            _flight = flight;
        }

        public void RequestPathIfNeeded(in MobSteeringInput input, ref MobSteeringResult result)
        {
            if (input.HasPathRequest || input.HasPathAgent == false)
                return;

            bool hasPath = input.HasPath;
            bool isPathStale = hasPath && math.distance(input.PathGoal, input.GoalPoint) > input.Settings.RepathDistance;
            bool needsHeightPath = NeedsTargetHeightPath(input, input.GoalPoint);
            bool isStuck = UpdateProgressAndCheckStuck(input, ref result);
            bool isWaitOver = input.Tick - result.LastRequestTick >= (uint)input.Settings.RepathTicks;
            bool needsPath = hasPath == false || ((isPathStale || isStuck || needsHeightPath) && isWaitOver);

            if (needsPath == false)
                return;

            result.RequestsPath = true;
            result.LastRequestTick = input.Tick;
        }

        private bool UpdateProgressAndCheckStuck(in MobSteeringInput input, ref MobSteeringResult result)
        {
            if (input.Tick - result.ProgressTick < (uint)input.Settings.StuckTicks)
                return false;

            float3 position = input.Position;
            bool hasMoved = math.distance(position, result.ProgressPosition) >= input.Settings.StuckDistance;
            result.ProgressPosition = position;
            result.ProgressTick = input.Tick;

            return hasMoved == false;
        }

        private bool NeedsTargetHeightPath(in MobSteeringInput input, float3 goal)
        {
            bool hasTargetPath = input.HasFlight && input.HasLivingTarget && input.HasPath && input.Waypoints != null && input.Waypoints.Length > 0;

            if (hasTargetPath == false)
                return false;

            bool isNearTarget = math.distance(input.Position.xz, goal.xz) <= input.Species.FlightNavigation.LocalRadius;
            float lastHeight = input.Waypoints[input.Waypoints.Length - 1].Feet.y;
            float goalHeight = _flight.GoalHeightOf(input);

            return isNearTarget && math.abs(lastHeight - goalHeight) > input.Species.FlightNavigation.LevelTolerance;
        }
    }
}
