namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>В каком тике идёт шаг действия — одинаково на сервере и в косметике владельца.</summary>
    /// <remarks>
    /// Шаг судится в заявленном тике своей команды, а не в тике старта замаха: за замах цель успевает
    /// перекатиться, а атакующий — пробежать метр. Сущность без команды (моб) живёт в тике сервера.
    /// </remarks>
    public static class ActionStepTiming
    {
        public static uint JudgedTickOf(GameEntity actor, uint currentTick)
        {
            bool hasClaimedTick = actor.hasInput;

            return hasClaimedTick ? actor.input.Value.ClaimedTick : currentTick;
        }
    }
}
