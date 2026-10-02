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

        /// <remarks>
        /// Статы есть и у серверной сущности, и у зеркала клиента — туда их кладёт репликатор. Источник
        /// мог умереть или уйти, а у зеркала статы могли ещё не приехать — тогда единица.
        /// </remarks>
        public static float DealtMultiplierOf(GameEntity source)
        {
            return MultiplierOf(source, CombatStatKind.DamageDealt);
        }

        public static float TakenMultiplierOf(GameEntity target)
        {
            return MultiplierOf(target, CombatStatKind.DamageTaken);
        }

        private static float MultiplierOf(GameEntity entity, CombatStatKind kind)
        {
            bool hasStats = entity != null && entity.isEnabled && entity.hasCombatStats;

            return hasStats ? entity.combatStats.Value.MultiplierOf(kind) : NEUTRAL_MULTIPLIER;
        }
    }
}
