namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>В каком тике идёт шаг действия — одинаково на сервере и в косметике владельца.</summary>
    /// <remarks>
    /// Каждый шаг судится в заявленном тике своей команды, а не в тике старта замаха:
    /// за замах цель успевает перекатиться или выйти из-под дыма, а атакующий — пробежать метр.
    /// По этому же тику инструкции действия решают, пора ли им срабатывать. Сущность без команды
    /// (будущий моб) ничего не заявляет и живёт в тике сервера.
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
