namespace _Project.Code.Shared.Gameplay.Features.CharacterCapabilities
{
    /// <summary>Разрешения самого персонажа; опора, ресурсы и окна действий проверяются отдельно.</summary>
    public readonly struct CharacterCapabilityState
    {
        public readonly bool IsAlive;
        public readonly bool CanMove;
        public readonly bool CanPerformCombatActions;
        public readonly bool CanJump;

        public CharacterCapabilityState(bool isAlive, bool canMove, bool canPerformCombatActions, bool canJump)
        {
            IsAlive = isAlive;
            CanMove = canMove;
            CanPerformCombatActions = canPerformCombatActions;
            CanJump = canJump;
        }
    }
}
