using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>Превращает команду ввода в намерение: мировое направление и запрос прыжка.</summary>
    public sealed class ApplyInputToMovementSystem : IteratingSystem
    {
        public ApplyInputToMovementSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Input, GameMatcher.Direction)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
        }

        protected override void Execute(GameEntity entity)
        {
            InputCommand command = entity.input.Value;
            float3 direction = entity.isCanMove ? MovementStep.WorldDirectionOf(command.MoveAxis, command.Yaw) : float3.zero;

            entity.ReplaceDirection(direction);

            bool wantsJump = command.IsJumpHeld && entity.isCanJump;

            if (wantsJump)
                entity.isJumpSelfRequest = true;
        }
    }
}
