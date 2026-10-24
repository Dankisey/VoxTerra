using _Project.Code.Shared.Combat.Actions;

namespace _Project.Code.Client.Presentation.Camera
{
    public sealed class BowDrawRule
    {
        private readonly ActionCharge _actionCharge;

        public BowDrawRule(ActionCharge actionChargeDependency)
        {
            _actionCharge = actionChargeDependency;
        }

        public bool IsDrawn(in CombatActionState action)
        {
            bool isBowShot = action.ActionId == (ushort)CombatActionId.Bow;

            return isBowShot && _actionCharge.IsCharging(action);
        }
    }
}
