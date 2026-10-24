using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.CharacterCapabilities
{
    public sealed class CharacterCapabilityRules
    {
        public CharacterCapabilityState Resolve(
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
            bool isAlive = isDead == false && IsDead(action) == false;
            bool canControl = isAlive && IsStaggered(action) == false && isHeldOrThrown == false;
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

        public bool IsStaggered(CombatActionState action)
        {
            return action.PhaseIndex == (byte)CombatActionPhase.Stagger;
        }

        public bool IsDead(CombatActionState action)
        {
            return action.PhaseIndex == (byte)CombatActionPhase.Dead;
        }

        public bool CanStart(CharacterCapabilityState capabilities, CombatActionDefinition action)
        {
            bool isUsableHere = action.IsUsableInWater || capabilities.CanPerformLandOnlyActions;

            return capabilities.CanPerformCombatActions && isUsableHere;
        }
    }
}
