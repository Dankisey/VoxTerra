namespace _Project.Code.Shared.Gameplay.Features.Melee
{
    /// <summary>В каком тике судят шаг удара — одинаково на сервере и в косметике владельца.</summary>
    /// <remarks>
    /// Каждый активный шаг судится в заявленном тике своей команды, а не в тике старта замаха:
    /// за замах цель успевает перекатиться или выйти из-под дыма, а атакующий — пробежать метр.
    /// Сущность без команды (будущий моб) ничего не заявляет и живёт в тике сервера.
    /// </remarks>
    public static class KatanaStrikeTiming
    {
        public static uint JudgedTickOf(GameEntity attacker, uint currentTick)
        {
            bool hasClaimedTick = attacker.hasInput;

            return hasClaimedTick ? attacker.input.Value.ClaimedTick : currentTick;
        }
    }
}
