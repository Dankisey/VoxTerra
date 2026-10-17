namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    /// <summary>Видна ли полоска здоровья над бойцом и насколько она полна — по его компонентам.</summary>
    /// <remarks>
    /// Полоска — у недавно ударенного: в зачистке видно, кого добивать, а экран не заставлен полосками
    /// всего лагеря.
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

        /// <summary>Жив и потерял часть здоровья: так видно, что крупный монстр ещё не вылечился.</summary>
        public static bool IsWounded(GameEntity combatant)
        {
            bool hasHealth = combatant != null && combatant.isEnabled && combatant.hasHealth && combatant.health.Max > NO_HEALTH;

            return hasHealth && combatant.isDead == false && combatant.health.Current < combatant.health.Max;
        }

        public static float ShareOf(GameEntity combatant)
        {
            return combatant.health.Current / combatant.health.Max;
        }
    }
}
