using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    public sealed class ApplyGravitySystem : IteratingSystem
    {
        private readonly IWorld _world;
        private readonly MovementSettings _settings;
        private readonly FlightStep _flightStep;
        private readonly MovementBodyReader _movementBodyReader;
        private readonly MovementStep _movementStep;
        private readonly StepUpRules _stepUpRules;
        private readonly SwimStep _swimStep;
        private readonly WaterDepth _waterDepth;

        public ApplyGravitySystem(Contexts contexts, IWorld world, MovementSettings settings,
            FlightStep flightStepDependency,
            MovementBodyReader movementBodyReaderDependency,
            MovementStep movementStepDependency,
            StepUpRules stepUpRulesDependency,
            SwimStep swimStepDependency,
            WaterDepth waterDepthDependency
        )
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.Velocity, GameMatcher.CapsuleShape, GameMatcher.Alive)
                .NoneOf(GameMatcher.PredictedMovement, GameMatcher.HeldBody)
            )
        {
            _flightStep = flightStepDependency;
            _movementBodyReader = movementBodyReaderDependency;
            _movementStep = movementStepDependency;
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
            {
                if (entity.hasSteppingUp)
                    entity.RemoveSteppingUp();

                return;
            }

            bool canFly = entity.hasFlight && entity.isCanMove;

            if (canFly)
            {
                float3 velocity = entity.velocity.Value;
                velocity.y = _flightStep.CalculateVerticalSpeed(entity.position.Value.y, velocity.y, entity.flight);
                entity.ReplaceVelocity(velocity);

                return;
            }

            float waterDepth = entity.isSwimming ? _waterDepth.Of(_world, entity.position.Value) : 0f;
            float bodyHeight = entity.capsuleShape.Height;
            bool isAfloat = entity.isSwimming && _swimStep.IsAtSurface(_settings.Swim, waterDepth, bodyHeight);

            if (TryRiseOntoStep(entity, isAfloat))
                return;

            if (entity.isSwimming)
            {
                Swim(entity, waterDepth, bodyHeight);

                return;
            }

            if (entity.isGrounded)
                return;

            entity.ReplaceVelocity(_movementStep.Fall(entity.velocity.Value, _settings));
        }

        private bool TryRiseOntoStep(GameEntity entity, bool isAfloat)
        {
            bool wasSteppingUp = entity.hasSteppingUp;
            float3 currentStep = wasSteppingUp ? entity.steppingUp.Direction : float3.zero;
            float3 velocity = entity.velocity.Value;
            float horizontalSpeed = math.length(new float3(velocity.x, 0f, velocity.z));
            bool canStep = entity.hasStepUp && entity.hasDirection && entity.isCanMove;
            float3 stepDirection = float3.zero;
            float riseSpeed = 0f;
            bool isRising = canStep && _stepUpRules.TryRise(
                _world,
                _movementBodyReader.Read(entity),
                entity.position.Value,
                horizontalSpeed,
                entity.direction.Value,
                entity.isGrounded,
                isAfloat,
                currentStep,
                out stepDirection,
                out riseSpeed
            );

            if (isRising)
            {
                velocity.y = riseSpeed;
                entity.ReplaceVelocity(velocity);
                entity.ReplaceSteppingUp(stepDirection);

                return true;
            }

            if (wasSteppingUp)
            {
                entity.ReplaceVelocity(_stepUpRules.WithoutLeftoverRise(velocity));
                entity.RemoveSteppingUp();
            }

            return false;
        }

        private void Swim(GameEntity entity, float waterDepth, float bodyHeight)
        {
            const bool WANTS_RISE = false;
            const bool WANTS_DIVE = false;

            float3 velocity = entity.velocity.Value;
            velocity.y = _swimStep.VerticalSpeedOf(velocity.y, waterDepth, bodyHeight, WANTS_RISE, WANTS_DIVE, _settings.Swim);
            entity.ReplaceVelocity(velocity);
        }
    }
}
