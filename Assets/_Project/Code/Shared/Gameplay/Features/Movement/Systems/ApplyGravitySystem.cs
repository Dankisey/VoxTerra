using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>Вертикаль тела: разрешённый полёт к заданной высоте, подъём на ступень, плавание либо обычная гравитация.</summary>
    /// <remarks>
    /// Группа требует <c>CapsuleShape</c>, то есть тело, а не просто скорость: иначе в неё попала бы
    /// стрела и падала с двойной гравитацией — своей и этой.
    /// </remarks>
    public sealed class ApplyGravitySystem : IteratingSystem
    {
        private readonly IWorld _world;
        private readonly MovementSettings _settings;

        public ApplyGravitySystem(Contexts contexts, IWorld world, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.Velocity, GameMatcher.CapsuleShape, GameMatcher.Alive)
                .NoneOf(GameMatcher.PredictedMovement, GameMatcher.HeldBody)
            )
        {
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
                velocity.y = FlightStep.CalculateVerticalSpeed(entity.position.Value.y, velocity.y, entity.flight);
                entity.ReplaceVelocity(velocity);

                return;
            }

            float waterDepth = entity.isSwimming ? WaterDepth.Of(_world, entity.position.Value) : 0f;
            float bodyHeight = entity.capsuleShape.Height;
            bool isAfloat = entity.isSwimming && SwimStep.IsAtSurface(_settings.Swim, waterDepth, bodyHeight);

            if (TryRiseOntoStep(entity, isAfloat))
                return;

            if (entity.isSwimming)
            {
                Swim(entity, waterDepth, bodyHeight);

                return;
            }

            if (entity.isGrounded)
                return;

            entity.ReplaceVelocity(MovementStep.Fall(entity.velocity.Value, _settings));
        }

        /// <remarks>
        /// Подъём — вертикаль, а у вертикали один владелец, поэтому ступень здесь, а не в перемещении.
        /// Кончившийся подъём гасит свою скорость и на земле, и в воздухе — когда тело отвернуло от уступа.
        /// </remarks>
        private bool TryRiseOntoStep(GameEntity entity, bool isAfloat)
        {
            bool wasSteppingUp = entity.hasSteppingUp;
            float3 currentStep = wasSteppingUp ? entity.steppingUp.Direction : float3.zero;
            float3 velocity = entity.velocity.Value;
            float horizontalSpeed = math.length(new float3(velocity.x, 0f, velocity.z));
            bool canStep = entity.hasStepUp && entity.hasDirection && entity.isCanMove;
            float3 stepDirection = float3.zero;
            float riseSpeed = 0f;
            bool isRising = canStep && StepUpRules.TryRise(
                _world,
                BodyOf(entity),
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
                entity.ReplaceVelocity(StepUpRules.WithoutLeftoverRise(velocity));
                entity.RemoveSteppingUp();
            }

            return false;
        }

        /// <remarks>Плавающий моб держится у поверхности и не ныряет; всплывает и при запрете движения.</remarks>
        private void Swim(GameEntity entity, float waterDepth, float bodyHeight)
        {
            const bool WANTS_RISE = false;
            const bool WANTS_DIVE = false;

            float3 velocity = entity.velocity.Value;
            velocity.y = SwimStep.VerticalSpeedOf(velocity.y, waterDepth, bodyHeight, WANTS_RISE, WANTS_DIVE, _settings.Swim);
            entity.ReplaceVelocity(velocity);
        }

        private static MovementBody BodyOf(GameEntity entity)
        {
            return new MovementBody
            {
                Radius = entity.capsuleShape.Radius,
                Height = entity.capsuleShape.Height,
                StepHeight = entity.stepUp.MaxHeight,
                StepSpeed = entity.stepUp.Speed
            };
        }
    }
}
