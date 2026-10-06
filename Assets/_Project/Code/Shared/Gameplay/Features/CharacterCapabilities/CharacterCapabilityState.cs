namespace _Project.Code.Shared.Gameplay.Features.CharacterCapabilities
{
    /// <summary>Разрешения самого персонажа; опора, ресурсы и окна действий проверяются отдельно.</summary>
    public readonly struct CharacterCapabilityState
    {
        public readonly bool IsAlive;
        public readonly bool CanMove;
        public readonly bool CanTurnToLookGoal;
        public readonly bool CanPerformCombatActions;
        public readonly bool CanJump;

        /// <summary>Копятся ли боевые нажатия в буфер, чтобы сработать, когда действовать снова можно.</summary>
        /// <remarks>
        /// Шире <see cref="CanPerformCombatActions"/>: в прерывании действовать нельзя, а нажатие дождётся его
        /// конца. На стене руки заняты, и нажатия не копятся. Читает только общий шаг игрока, поэтому
        /// ECS-компонента у разрешения нет.
        /// </remarks>
        public readonly bool CanBufferCombatInput;

        /// <summary>Можно начинать действия, негодные для воды: рывок и способности без пометки.</summary>
        /// <remarks>Уже <see cref="CanPerformCombatActions"/>; годное для воды действие его не спрашивает.</remarks>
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
