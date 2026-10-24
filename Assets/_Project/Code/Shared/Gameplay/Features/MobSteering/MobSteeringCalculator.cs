using _Project.Code.Shared.Navigation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    public sealed class MobSteeringCalculator
    {
        private const float ARRIVAL_MIN_SHARE = 0.15f;
        private const float NO_SPEED_SHARE_LIMIT = float.PositiveInfinity;
        private readonly MobFlightGeometry _flightGeometry;
        private readonly MobPathProgress _progress;
        private readonly MobPathRequests _requests;
        private readonly MobSteeringSpeed _speed;
        private readonly GroundMobPathFollower _ground;
        private readonly FlyingMobPathFollower _flying;
        private readonly MobPathMath _mobPathMath;

        public MobSteeringCalculator(MobPathMath mobPathMathDependency)
        {
            _mobPathMath = mobPathMathDependency;
            _flightGeometry = new MobFlightGeometry(mobPathMathDependency: _mobPathMath);
            _progress = new MobPathProgress(_flightGeometry, mobPathMathDependency: _mobPathMath);
            _requests = new MobPathRequests(_flightGeometry);
            _speed = new MobSteeringSpeed(mobPathMathDependency: _mobPathMath);
            _ground = new GroundMobPathFollower(_progress, mobPathMathDependency: _mobPathMath);
            _flying = new FlyingMobPathFollower(_progress, _flightGeometry, mobPathMathDependency: _mobPathMath);
        }

        public MobSteeringResult Calculate(in MobSteeringInput input, MobSteeringResult result)
        {
            if (input.IsGoalStraight)
            {
                RunStraight(input, ref result);

                return result;
            }

            Steer(input, ref result, out float3 heading, out float wantedShare, out float maxShare);
            _speed.Apply(input, heading, wantedShare, maxShare, ref result);

            return result;
        }

        private void RunStraight(in MobSteeringInput input, ref MobSteeringResult result)
        {
            result.IsArrived = false;
            _progress.ResetProgress(input, ref result);
            float3 heading = math.normalizesafe(_mobPathMath.Flat(input.GoalPoint - input.Position));
            result.SpeedShare = input.GoalSpeedShare;
            result.Direction = heading * input.GoalSpeedShare;
        }

        private void Steer(
            in MobSteeringInput input,
            ref MobSteeringResult result,
            out float3 heading,
            out float wantedShare,
            out float maxShare
        )
        {
            heading = float3.zero;
            wantedShare = 0f;
            maxShare = NO_SPEED_SHARE_LIMIT;

            if (input.HasGoal == false)
            {
                result.IsArrived = false;
                _progress.ResetProgress(input, ref result);

                return;
            }

            float3 position = input.Position;
            float distanceToGoal = math.length(_mobPathMath.Flat(input.GoalPoint - position));
            float stopDistance = result.IsArrived ? input.GoalStopDistance + input.Species.RestartMargin : input.GoalStopDistance;
            float levelHeight = _flightGeometry.LevelHeightOf(input);
            float goalHeight = _flightGeometry.GoalHeightOf(input);

            // Mid-jump arrival would stop the run-up and drop the body below the ledge.
            bool isStanding = input.IsGrounded || input.IsSwimming || input.HasFlight;
            // A partial flight endpoint cannot prove arrival at the goal height.
            bool canFinishFlight = input.HasFlight == false || (input.HasPath && input.PathFailure != PathFailure.NodeLimit);
            bool isAtGoal = isStanding && canFinishFlight && distanceToGoal <= stopDistance && math.abs(goalHeight - position.y) <= levelHeight;

            if (isAtGoal)
            {
                result.IsArrived = true;
                _progress.ResetProgress(input, ref result);

                return;
            }

            result.IsArrived = false;
            result.FollowsPath = true;
            _requests.RequestPathIfNeeded(input, ref result);

            bool needsRunUp;
            bool followsPath = input.HasFlight
                ? _flying.TryFollow(input, ref result, out heading, out needsRunUp, out maxShare)
                : _ground.TryFollow(input, ref result, out heading, out needsRunUp);

            if (followsPath == false)
                return;

            // Goal braking would remove the run-up needed to clear a nearby ledge.
            float brakingShare = math.saturate((distanceToGoal - input.GoalStopDistance) / math.max(input.Species.BrakingDistance, math.EPSILON));
            float goalShare = needsRunUp ? 1f : math.max(brakingShare, ARRIVAL_MIN_SHARE);
            wantedShare = input.GoalSpeedShare * goalShare;
        }

    }
}
