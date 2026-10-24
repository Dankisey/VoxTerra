using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    public sealed class DecayPendingImpulsesSystem : IteratingSystem
    {
        private readonly MovementSettings _settings;
        private readonly MovementStep _movementStep;

        public DecayPendingImpulsesSystem(Contexts contexts, MovementSettings settings, MovementStep movementStepDependency)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.PendingImpulse).NoneOf(GameMatcher.PredictedMovement))
        {
            _movementStep = movementStepDependency;
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            bool isHeld = entity.isGrounded || entity.isSwimming;

            entity.ReplacePendingImpulse(_movementStep.ImpulseKeptAfterTick(entity.pendingImpulse.Value, isHeld, _settings));
        }
    }
}
