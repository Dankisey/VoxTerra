using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using _Project.Code.Shared.Gameplay.Features.MobSteering;
using _Project.Code.Shared.Gameplay.Features.Navigation;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering.Systems
{
    public sealed class SteerMobsAlongPathsSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly MobSettings _settings;
        private readonly MobSteeringCalculator _steering;
        private readonly FlightGoalRules _flightGoalRules;
        private readonly MobPathMath _mobPathMath;

        public SteerMobsAlongPathsSystem(Contexts contexts, IWorld world, MobSettings settings,
            FlightGoalRules flightGoalRulesDependency,
            MobPathMath mobPathMathDependency
        )
            : base(contexts.game, GameMatcher.AllOf(
                    GameMatcher.Mob,
                    GameMatcher.MobSpeciesId,
                    GameMatcher.MobSteering,
                    GameMatcher.Position,
                    GameMatcher.Rotation,
                    GameMatcher.Direction,
                    GameMatcher.MoveSpeed
                )
                .NoneOf(GameMatcher.Dead)
            )
        {
            _flightGoalRules = flightGoalRulesDependency;
            _mobPathMath = mobPathMathDependency;
            _game = contexts.game;
            _world = world;
            _settings = settings;
            _steering = new MobSteeringCalculator(mobPathMathDependency: _mobPathMath);
        }

        protected override void Execute(GameEntity mob)
        {
            bool isClimbing = mob.hasClimb && mob.climb.Value.Mode != ClimbMode.None;

            if (isClimbing)
                return;

            MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);

            if (species == null)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            MobSteeringInput input = new MobSteeringInput(mob, _game, _world, _settings, species, tick, flightGoalRulesDependency: _flightGoalRules);
            MobSteeringResult previous = new MobSteeringResult(mob.mobSteering, mob.isMobArrived);
            MobSteeringResult result = _steering.Calculate(input, previous);
            Apply(mob, input, result);
        }

        private void Apply(GameEntity mob, in MobSteeringInput input, in MobSteeringResult result)
        {
            if (result.FollowsPath)
                mob.isMobArrived = false;

            if (result.RequestsPath)
                mob.AddFindPathSelfRequest(input.GoalPoint, input.Tick);

            mob.isMobArrived = result.IsArrived;

            if (result.ChangesFlightHeight)
                mob.ReplaceFlight(result.FlightHeight, mob.flight.VerticalSpeed, mob.flight.VerticalAcceleration);

            if (result.RequestsJump)
                mob.isJumpSelfRequest = true;

            mob.ReplaceDirection(result.Direction);
            mob.ReplaceMobSteering(
                result.SpeedShare,
                result.WaypointIndex,
                result.PathFoundAtTick,
                result.LastRequestTick,
                result.ProgressPosition,
                result.ProgressTick
            );
        }
    }
}
