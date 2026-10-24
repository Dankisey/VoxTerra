using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    public sealed class MarkSwimmingSystem : IteratingSystem
    {
        private readonly IWorld _world;
        private readonly MovementSettings _settings;
        private readonly SwimStep _swimStep;
        private readonly WaterDepth _waterDepth;

        public MarkSwimmingSystem(Contexts contexts, IWorld world, MovementSettings settings,
            SwimStep swimStepDependency,
            WaterDepth waterDepthDependency
        )
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Swimmer, GameMatcher.Alive)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
            _swimStep = swimStepDependency;
            _waterDepth = waterDepthDependency;
            _world = world;
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            float waterDepth = _waterDepth.Of(_world, entity.position.Value);
            bool isClimbing = entity.hasClimb && entity.climb.Value.Mode != ClimbMode.None;

            entity.isSwimming = isClimbing == false && _swimStep.IsSwimming(_settings.Swim, waterDepth, entity.capsuleShape.Height);
        }
    }
}
