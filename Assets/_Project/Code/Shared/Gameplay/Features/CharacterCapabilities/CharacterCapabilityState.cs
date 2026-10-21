namespace _Project.Code.Shared.Gameplay.Features.CharacterCapabilities
{
    public readonly struct CharacterCapabilityState
    {
        public readonly bool IsAlive;
        public readonly bool CanMove;
        public readonly bool CanTurnToLookGoal;
        public readonly bool CanPerformCombatActions;
        public readonly bool CanJump;

        public readonly bool CanBufferCombatInput;

        public readonly bool CanPerformLandOnlyActions;

        public CharacterCapabilityState(
            bool isAlive,
            bool canMove,
            bool canTurnToLookGoal,
            bool canPerformCombatActions,
            bool canJump,
            bool canBufferCombatInput,
            bool canPerformLandOnlyActions
        )
        {
            IsAlive = isAlive;
            CanMove = canMove;
            CanTurnToLookGoal = canTurnToLookGoal;
            CanPerformCombatActions = canPerformCombatActions;
            CanJump = canJump;
            CanBufferCombatInput = canBufferCombatInput;
            CanPerformLandOnlyActions = canPerformLandOnlyActions;
        }
    }
}
