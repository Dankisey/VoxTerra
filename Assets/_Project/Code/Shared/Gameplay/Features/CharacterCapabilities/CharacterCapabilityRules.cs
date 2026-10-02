using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Shared.Gameplay.Features.CharacterCapabilities
{
    /// <summary>Общие правила разрешений для серверной ECS и чистого шага владельца.</summary>
    public static class CharacterCapabilityRules
    {
        public static CharacterCapabilityState Resolve(bool isDead, CombatActionState action)
        {
            bool isAlive = isDead == false && CombatActionStateMachine.IsDead(action) == false;
            bool canControl = isAlive && CombatActionStateMachine.IsStaggered(action) == false;
            bool isDodging = action.ActionId == (ushort)CombatActionId.Dodge;

            return new CharacterCapabilityState(isAlive, canControl, canControl, canControl && isDodging == false);
        }
    }
}
