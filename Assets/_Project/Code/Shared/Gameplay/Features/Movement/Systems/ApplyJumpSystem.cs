using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>Пытается прыгнуть и снимает self-запрос, в том числе при запрете или отсутствии опоры.</summary>
    public sealed class ApplyJumpSystem : IteratingSystem
    {
        public ApplyJumpSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.JumpSelfRequest)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
        }

        protected override void Execute(GameEntity entity)
        {
            bool canJump = entity.isCanJump && entity.isGrounded && entity.hasJumpSpeed && entity.hasVelocity;
            entity.isJumpSelfRequest = false;

            if (canJump == false)
                return;

            entity.ReplaceVelocity(MovementStep.WithJumpSpeed(entity.velocity.Value, entity.jumpSpeed.Value));
            entity.isGrounded = false;
        }
    }
}
