using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.CharacterCapabilities
{
    /// <summary>Общие правила разрешений для серверной ECS и чистого шага владельца.</summary>
    public static class CharacterCapabilityRules
    {
        /// <remarks>
        /// На стене руки заняты: двигаться и прыгать (отскок) можно, а бить, стрелять и уклоняться — нет.
        /// Пловец бьёт и стреляет, но действия только для суши — рывок и большинство способностей — ему закрыты.
        /// На планере руки держат перекладину: боя нет, как на стене.
        /// Действие, держащее на месте (<paramref name="isRooted"/>), забирает ход и поворот, но не бой и не прыжок-реакцию толчка.
        /// Тело в чужой руке или в полёте броска (<paramref name="isHeldOrThrown"/>) живо, но собой не управляет, как оглушённое.
        /// </remarks>
        public static CharacterCapabilityState Resolve(
            bool isDead,
            CombatActionState action,
            ClimbState climb,
            bool isSwimming,
            bool isGliding,
            bool hasTrackedAim = false,
            bool isRooted = false,
            bool isHeldOrThrown = false
        )
        {
            bool isAlive = isDead == false && CombatActionStateMachine.IsDead(action) == false;
            bool canControl = isAlive && CombatActionStateMachine.IsStaggered(action) == false && isHeldOrThrown == false;
            bool canMove = canControl && isRooted == false;
            bool hasNoAction = action.ActionId == (ushort)CombatActionId.None;
            bool canTurnToLookGoal = canMove && (hasNoAction || hasTrackedAim);
            bool isDodging = action.ActionId == (ushort)CombatActionId.Dodge;
            bool isOnWall = climb.Mode != ClimbMode.None;
            bool areHandsBusy = isOnWall || isGliding;
            bool canPerformCombatActions = canControl && areHandsBusy == false;
            bool canJump = canControl && isDodging == false;
            bool canBufferCombatInput = isAlive && areHandsBusy == false;
            bool canPerformLandOnlyActions = canPerformCombatActions && isSwimming == false;

            return new CharacterCapabilityState(isAlive, canMove, canTurnToLookGoal, canPerformCombatActions, canJump, canBufferCombatInput, canPerformLandOnlyActions);
        }

        public static bool CanStart(CharacterCapabilityState capabilities, CombatActionDefinition action)
        {
            bool isUsableHere = action.IsUsableInWater || capabilities.CanPerformLandOnlyActions;

            return capabilities.CanPerformCombatActions && isUsableHere;
        }
    }
}
