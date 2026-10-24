using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Navigation;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    public readonly struct MobSteeringInput
    {
        public readonly IWorld World;
        public readonly MobSettings Settings;
        public readonly MobSpeciesDefinition Species;
        public readonly uint Tick;
        public readonly float3 Position;
        public readonly quaternion Rotation;
        public readonly float MoveSpeed;
        public readonly bool HasGoal;
        public readonly float3 GoalPoint;
        public readonly float GoalSpeedShare;
        public readonly float GoalStopDistance;
        public readonly bool IsGoalStraight;
        public readonly bool HasFlight;
        public readonly float FlightTargetHeight;
        public readonly float FlightVerticalSpeed;
        public readonly bool HasLivingTarget;
        public readonly bool IsGoalAtEnemy;
        public readonly bool HasPath;
        public readonly PathWaypoint[] Waypoints;
        public readonly float3 PathGoal;
        public readonly uint PathFoundAtTick;
        public readonly bool PathReachesGoal;
        public readonly PathFailure PathFailure;
        public readonly bool HasPathAgent;
        public readonly bool HasPathRequest;
        public readonly bool IsGrounded;
        public readonly bool IsSwimming;
        public readonly bool IsSteppingUp;
        public readonly float Radius;
        public readonly float Height;
        public readonly bool LooksWhileMoving;
        private readonly FlightGoalRules _flightGoalRules;

        public MobSteeringInput(GameEntity mob, GameContext game, IWorld world, MobSettings settings, MobSpeciesDefinition species, uint tick,
            FlightGoalRules flightGoalRulesDependency
        )
        {
            _flightGoalRules = flightGoalRulesDependency;
            World = world;
            Settings = settings;
            Species = species;
            Tick = tick;
            Position = mob.position.Value;
            Rotation = mob.rotation.Value;
            MoveSpeed = mob.moveSpeed.Value;
            HasGoal = mob.hasMobMoveGoal;
            GoalPoint = HasGoal ? mob.mobMoveGoal.Point : float3.zero;
            GoalSpeedShare = HasGoal ? mob.mobMoveGoal.SpeedShare : 0f;
            GoalStopDistance = HasGoal ? mob.mobMoveGoal.StopDistance : 0f;
            IsGoalStraight = HasGoal && mob.mobMoveGoal.IsStraight;
            HasFlight = mob.hasFlight;
            FlightTargetHeight = HasFlight ? mob.flight.TargetHeight : 0f;
            FlightVerticalSpeed = HasFlight ? mob.flight.VerticalSpeed : 0f;
            HasPath = mob.hasPath;
            Waypoints = HasPath ? mob.path.Waypoints : null;
            PathGoal = HasPath ? mob.path.Goal : float3.zero;
            PathFoundAtTick = HasPath ? mob.path.FoundAtTick : 0;
            PathReachesGoal = HasPath && mob.path.ReachesGoal;
            PathFailure = HasPath ? mob.path.Failure : PathFailure.None;
            HasPathAgent = mob.hasPathAgent;
            HasPathRequest = mob.hasFindPathSelfRequest;
            IsGrounded = mob.isGrounded;
            IsSwimming = mob.isSwimming;
            IsSteppingUp = mob.hasSteppingUp;
            Radius = mob.hasCapsuleShape ? mob.capsuleShape.Radius : species.Radius;
            Height = mob.hasCapsuleShape ? mob.capsuleShape.Height : species.Height;
            LooksWhileMoving = mob.hasMobLookGoal && mob.mobLookGoal.WhileMoving;

            GameEntity target = mob.hasMobTarget ? game.GetEntityWithNetworkId(mob.mobTarget.NetworkId) : null;
            HasLivingTarget = target != null && target.isDead == false && target.hasPosition;

            IsGoalAtEnemy = HasGoal && HasFlight && HasLivingTarget
                && _flightGoalRules.IsGoalAtEnemy(mob, GoalPoint, settings.RepathDistance);
        }
    }
}
