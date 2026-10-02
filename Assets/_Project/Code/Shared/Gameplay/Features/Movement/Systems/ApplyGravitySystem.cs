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
        /// <summary>Насколько вперёд щупается ступень: тело, упёршееся в стену, стоит к ней вплотную.</summary>
        private const float STEP_PROBE_DISTANCE = 0.05f;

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
            {
                StopRisingOnGround(entity);

                return;
            }

            entity.ReplaceVelocity(MovementStep.Fall(entity.velocity.Value, _settings));
        }

        /// <remarks>
        /// Подъём — вертикаль, а у вертикали один владелец, поэтому ступень здесь, а не в перемещении.
        /// Тело поднимается со скоростью ступени и последним тиком ровно до верха уступа; горизонталь
        /// того же тика уже проходит над ним. Начать можно только с земли, продолжить — пока тело идёт вверх.
        /// </remarks>
        private bool TryRiseOntoStep(GameEntity entity)
        {
            float3 velocity = entity.velocity.Value;
            bool isOnGroundOrRising = entity.isGrounded || velocity.y > 0f;
            bool canStep = entity.hasStepUp && entity.hasDirection && entity.isCanMove && isOnGroundOrRising;

            if (canStep == false)
                return false;

            float3 wanted = entity.direction.Value;
            float3 flatWanted = new float3(wanted.x, 0f, wanted.z);

            if (MovementStep.HasMoveDirection(flatWanted) == false)
                return false;

            float3 direction = flatWanted / math.length(flatWanted);
            float3 feet = entity.position.Value;
            StepUpComponent step = entity.stepUp;
            CapsuleShapeComponent shape = entity.capsuleShape;
            bool hasStep = LedgeFinder.TryFindAhead(
                _world,
                feet,
                direction,
                STEP_PROBE_DISTANCE,
                shape.Radius,
                shape.Height,
                step.MaxHeight,
                out float ledgeTop
            );

            if (hasStep == false)
                return false;

            float speedToTop = (ledgeTop - feet.y) / SimulationTime.TICK_DELTA;
            velocity.y = math.min(step.Speed, speedToTop);
            entity.ReplaceVelocity(velocity);

            return true;
        }

        /// <remarks>Остаток подъёма после последнего тика ступени иначе подбросил бы тело над уступом.</remarks>
        private static void StopRisingOnGround(GameEntity entity)
        {
            float3 velocity = entity.velocity.Value;
            bool isStillRising = entity.hasStepUp && velocity.y > 0f;

            if (isStillRising == false)
                return;

            velocity.y = 0f;
            entity.ReplaceVelocity(velocity);
        }
    }
}
