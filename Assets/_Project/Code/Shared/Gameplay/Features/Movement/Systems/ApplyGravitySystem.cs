using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>Вертикаль тела: разрешённый полёт к заданной высоте, подъём на ступень либо обычная гравитация.</summary>
    /// <remarks>
    /// Группа требует <c>CapsuleShape</c>, то есть тело, а не просто скорость: без этого
    /// в неё попадала стрела и падала с двойной гравитацией — своей и этой.
    /// </remarks>
    public sealed class ApplyGravitySystem : IteratingSystem
    {
        private readonly IWorld _world;
        private readonly MovementSettings _settings;

        public ApplyGravitySystem(Contexts contexts, IWorld world, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.Velocity, GameMatcher.CapsuleShape, GameMatcher.Alive)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
            _world = world;
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            bool canFly = entity.hasFlight && entity.isCanMove;

            if (canFly)
            {
                float3 velocity = entity.velocity.Value;
                velocity.y = FlightStep.CalculateVerticalSpeed(entity.position.Value.y, velocity.y, entity.flight);
                entity.ReplaceVelocity(velocity);

                return;
            }

            if (TryRiseOntoStep(entity))
                return;

            if (entity.isGrounded)
                return;

            entity.ReplaceVelocity(MovementStep.Fall(entity.velocity.Value, _settings));
        }

        /// <remarks>
        /// Подъём — вертикаль, а у вертикали один владелец, поэтому ступень здесь, а не в перемещении.
        /// Кончившийся подъём гасит свою скорость и на земле, и в воздухе — когда тело отвернуло от уступа.
        /// </remarks>
        private bool TryRiseOntoStep(GameEntity entity)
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
