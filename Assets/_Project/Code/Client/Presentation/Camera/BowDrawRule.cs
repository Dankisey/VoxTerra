using _Project.Code.Shared.Combat.Actions;

namespace _Project.Code.Client.Presentation.Camera
{
    /// <summary>Натянут ли лук: тетиву тянут или держат, выстрела ещё не было.</summary>
    /// <remarks>
    /// Чистое правило над состоянием действия: камера прицела спрашивает его у предсказанного состояния
    /// своего персонажа, и выпуск или отмена сразу возвращают обычную боевую камеру.
    /// </remarks>
    public static class BowDrawRule
    {
        public static bool IsDrawn(in CombatActionState action)
        {
            bool isBowShot = action.ActionId == (ushort)CombatActionId.Bow;

            return isBowShot && ActionCharge.IsCharging(action);
        }
    }
}
