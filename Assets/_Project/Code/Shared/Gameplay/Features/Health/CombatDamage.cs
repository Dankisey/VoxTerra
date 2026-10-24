using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    public static class CombatDamage
    {
        private const float NEUTRAL_MULTIPLIER = 1f;

        public static float FullAmount(float amount, GameEntity source, GameEntity target)
        {
            return amount * DealtMultiplierOf(source) * TakenMultiplierOf(target);
        }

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
