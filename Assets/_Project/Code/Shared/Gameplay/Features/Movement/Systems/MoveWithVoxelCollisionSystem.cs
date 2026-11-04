using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    public sealed class MoveWithVoxelCollisionSystem : IteratingSystem
    {
        private const bool CANNOT_STEP_FROM_A_FALL = false;

        private readonly IWorld _world;
        private readonly MovementSettings _settings;
        private readonly MovementBodyReader _movementBodyReader;
        private readonly StepUpRules _stepUpRules;
        private readonly SwimStep _swimStep;
        private readonly WaterDepth _waterDepth;

        public MoveWithVoxelCollisionSystem(Contexts contexts, IWorld world, MovementSettings settings,
            MovementBodyReader movementBodyReaderDependency,
            StepUpRules stepUpRulesDependency,
            SwimStep swimStepDependency,
            WaterDepth waterDepthDependency
        )
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.Velocity, GameMatcher.CapsuleShape, GameMatcher.Alive)
                .NoneOf(GameMatcher.PredictedMovement, GameMatcher.HeldBody)
            )
        {
            _movementBodyReader = movementBodyReaderDependency;
            _stepUpRules = stepUpRulesDependency;
            _swimStep = swimStepDependency;
            _waterDepth = waterDepthDependency;
            _world = world;
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            bool isClimbing = entity.hasClimb && entity.climb.Value.Mode != ClimbMode.None;

            if (isClimbing)
                return;

            float3 position = entity.position.Value;
            float3 velocity = entity.velocity.Value;
            _stepUpRules.MoveThroughVoxelsSteppingUp(_world, _settings, _movementBodyReader.Read(entity), FootingOf(entity), ref position, ref velocity);

            entity.ReplacePosition(position);
            entity.ReplaceVelocity(velocity);
        }

        private StepUpFooting FootingOf(GameEntity entity)
        {
            bool canStep = entity.hasStepHeight && entity.isCanMove;

            if (canStep == false)
                return StepUpFooting.None;

            bool isAfloat = entity.isSwimming && _swimStep.IsAtSurface(_settings.Swim, _waterDepth.Of(_world, entity.position.Value), entity.capsuleShape.Height);

            return _stepUpRules.FootingOf(entity.isGrounded, isAfloat, CANNOT_STEP_FROM_A_FALL);
        }
    }
}
