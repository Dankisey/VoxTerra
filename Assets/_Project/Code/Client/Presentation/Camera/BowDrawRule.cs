using _Project.Code.Shared.Combat.Actions;

namespace _Project.Code.Client.Presentation.Camera
{
    public static class BowDrawRule
    {
        public static bool IsDrawn(in CombatActionState action)
        {
            bool isBowShot = action.ActionId == (ushort)CombatActionId.Bow;

            return isBowShot && ActionCharge.IsCharging(action);
        }
    }
}
