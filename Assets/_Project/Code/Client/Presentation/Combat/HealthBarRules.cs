namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Видна ли полоска здоровья над бойцом и насколько она полна — по его компонентам.</summary>
    /// <remarks>
    /// Полоска — у недавно ударенного (решение плана 11): в зачистке видно, кого добивать, а экран
    /// не заставлен полосками всего лагеря. Правило одно для существ и игроков; своему персонажу
    /// полоску не рисует сервис — его здоровье в HUD экрана. Тик удара в общей оси сети, как и тик зрителя: у клиента его кладёт в зеркало
    /// репликатор, у своего персонажа — сверка.
    /// </remarks>
    public static class HealthBarRules
    {
        private const uint NEVER_DAMAGED = 0u;
        private const float NO_HEALTH = 0f;

        public static bool IsShownAt(GameEntity combatant, uint tick, int shownTicks)
        {
            bool hasHealth = combatant != null
                && combatant.isEnabled
                && combatant.hasHealth
                && combatant.hasLastDamagedTick
                && combatant.health.Max > NO_HEALTH;

            if (hasHealth == false || combatant.isDead)
                return false;

            uint lastDamagedTick = combatant.lastDamagedTick.Value;
            bool wasEverHit = lastDamagedTick != NEVER_DAMAGED;

            return wasEverHit && tick < lastDamagedTick + (uint)shownTicks;
        }

        public static float ShareOf(GameEntity combatant)
        {
            return combatant.health.Current / combatant.health.Max;
        }
    }
}
