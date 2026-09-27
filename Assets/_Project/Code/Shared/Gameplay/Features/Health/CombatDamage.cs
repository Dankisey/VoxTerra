using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Единственное место, где сила удара умножается на множители урона обеих сторон.</summary>
    /// <remarks>
    /// Спрашивают его и списание здоровья на сервере, и цифра попадания у клиента: разойдясь,
    /// они разошлись бы молча — на экране одно число, в здоровье другое. Обрезки по здоровью
    /// здесь нет: цифра показывает полную силу удара, а обрезает только списание.
    /// </remarks>
    public static class CombatDamage
    {
        private const float NEUTRAL_MULTIPLIER = 1f;

        /// <remarks>Порядок умножения держит последний бит результата: база, затем бьющий, затем цель.</remarks>
        public static float FullAmount(float amount, GameEntity source, GameEntity target)
        {
            return amount * DealtMultiplierOf(source) * TakenMultiplierOf(target);
        }

        /// <remarks>Источник мог умереть или уйти, а у зеркала без присланных полей множителя нет — тогда единица.</remarks>
        public static float DealtMultiplierOf(GameEntity source)
        {
            bool isPresent = source != null && source.isEnabled;

            if (isPresent == false)
                return NEUTRAL_MULTIPLIER;

            if (source.hasCombatStats)
                return source.combatStats.Value.MultiplierOf(CombatStatKind.DamageDealt);

            return source.hasSyncedDamageMultipliers ? source.syncedDamageMultipliers.Dealt : NEUTRAL_MULTIPLIER;
        }

        public static float TakenMultiplierOf(GameEntity target)
        {
            bool isPresent = target != null && target.isEnabled;

            if (isPresent == false)
                return NEUTRAL_MULTIPLIER;

            if (target.hasCombatStats)
                return target.combatStats.Value.MultiplierOf(CombatStatKind.DamageTaken);

            return target.hasSyncedDamageMultipliers ? target.syncedDamageMultipliers.Taken : NEUTRAL_MULTIPLIER;
        }
    }
}
