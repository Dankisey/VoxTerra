using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    public sealed class ApplyInputToMovementSystem : IteratingSystem
    {
        private readonly MovementStep _movementStep;

        public ApplyInputToMovementSystem(Contexts contexts, MovementStep movementStepDependency)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Input, GameMatcher.Direction)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
            _movementStep = movementStepDependency;
        }

        protected override void Execute(GameEntity entity)
        {
            InputCommand command = entity.input.Value;
            float3 direction = entity.isCanMove ? _movementStep.WorldDirectionOf(command.MoveAxis, command.Yaw) : float3.zero;

            entity.ReplaceDirection(direction);

            bool wantsJump = command.IsJumpHeld && entity.isCanJump;

            if (wantsJump)
                entity.isJumpSelfRequest = true;
        }
    }
}
