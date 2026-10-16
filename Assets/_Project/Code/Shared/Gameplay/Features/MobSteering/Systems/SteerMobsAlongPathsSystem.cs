using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering.Systems
{
    /// <summary>Снимает данные тика и единолично применяет результат рулёжки.</summary>
    public sealed class SteerMobsAlongPathsSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly MobSettings _settings;
        private readonly MobSteeringCalculator _steering;

        public SteerMobsAlongPathsSystem(Contexts contexts, IWorld world, MobSettings settings)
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
            _game = contexts.game;
            _world = world;
            _settings = settings;
            _steering = new MobSteeringCalculator();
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
            MobSteeringInput input = new MobSteeringInput(mob, _game, _world, _settings, species, tick);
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
