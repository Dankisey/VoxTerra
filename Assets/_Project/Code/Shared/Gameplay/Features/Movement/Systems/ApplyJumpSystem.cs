using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    public sealed class ApplyJumpSystem : IteratingSystem
    {
        private readonly MovementStep _movementStep;

        public ApplyJumpSystem(Contexts contexts, MovementStep movementStepDependency)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.JumpSelfRequest)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
            _movementStep = movementStepDependency;
        }

        protected override void Execute(GameEntity entity)
        {
            bool canJump = entity.isCanJump && entity.isGrounded && entity.hasJumpSpeed && entity.hasVelocity;
            entity.isJumpSelfRequest = false;

            if (canJump == false)
                return;

            entity.ReplaceVelocity(_movementStep.WithJumpSpeed(entity.velocity.Value, entity.jumpSpeed.Value));
            entity.isGrounded = false;
        }
    }
}
