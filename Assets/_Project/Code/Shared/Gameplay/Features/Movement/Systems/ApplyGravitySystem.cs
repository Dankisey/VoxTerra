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
        private readonly MovementStep _movementStep;
        private readonly SwimStep _swimStep;
        private readonly WaterDepth _waterDepth;

        public ApplyGravitySystem(Contexts contexts, IWorld world, MovementSettings settings,
            FlightStep flightStepDependency,
            MovementStep movementStepDependency,
            SwimStep swimStepDependency,
            WaterDepth waterDepthDependency
        )
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.Velocity, GameMatcher.CapsuleShape, GameMatcher.Alive)
                .NoneOf(GameMatcher.PredictedMovement, GameMatcher.HeldBody)
            )
        {
            _flightStep = flightStepDependency;
            _movementStep = movementStepDependency;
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

            if (entity.isSwimming)
            {
                Swim(entity, waterDepth, bodyHeight);

                return;
            }

            if (entity.isGrounded)
                return;

            entity.ReplaceVelocity(_movementStep.Fall(entity.velocity.Value, _settings));
        }

        private void Swim(GameEntity entity, float waterDepth, float bodyHeight)
        {
            const bool WANTS_RISE = false;
            const bool SINKS_WITHOUT_RISE = false;

            float3 velocity = entity.velocity.Value;
            velocity.y = _swimStep.VerticalSpeedOf(velocity.y, waterDepth, bodyHeight, WANTS_RISE, SINKS_WITHOUT_RISE, _settings.Swim);
            entity.ReplaceVelocity(velocity);
        }
    }
}
