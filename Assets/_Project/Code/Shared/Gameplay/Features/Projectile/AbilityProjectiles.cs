using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Сколько снарядов выпускает способность — столько ключей владелец разложит по её действию.</summary>
    public static class AbilityProjectiles
    {
        public static int CountOf(AbilityDefinition ability)
        {
            if (ability == null || ability.Effects == null)
                return 0;

            int count = 0;

            foreach (CombatEffectData effect in ability.Effects)
            {
                if (IsProjectileLaunch(effect))
                    count++;
            }

            return count;
        }

        /// <remarks>Эффект без снаряда сервер пропускает, не заводя под него номера, — владелец тоже.</remarks>
        public static bool IsProjectileLaunch(CombatEffectData effect)
        {
            return effect is SpawnProjectileCombatEffectData spawn && spawn.Projectile != null;
        }
    }
}
