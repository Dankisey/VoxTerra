using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Проверяет заранее, что достижимые наборы статусов и модификаторов влезут в пределы состояния.</summary>
    /// <remarks>
    /// Пределы жёсткие (<see cref="CombatRuntimeLimits"/>), потому что наборы целиком входят
    /// в снапшот. Переполнение в игре не молчит, но лучше не допустить его ещё до сессии.
    /// </remarks>
    public static class CombatRuntimeCapacityValidator
    {
        private const int GLOBAL_STATUS_INSTANCES = 1;

        public static void Validate(CombatCatalogData data, List<string> errors)
        {
            int statusInstances = CountStatusInstances(data.Statuses);

            if (statusInstances > CombatRuntimeLimits.STATUS_CAPACITY)
            {
                errors.Add(
                    "Статусы: достижимый максимум " + statusInstances
                    + " не помещается в runtime capacity " + CombatRuntimeLimits.STATUS_CAPACITY
                );
            }

            int modifierDefinitions = CountModifiers(data);

            if (modifierDefinitions > CombatRuntimeLimits.STAT_MODIFIER_CAPACITY)
            {
                errors.Add(
                    "Модификаторы: достижимый минимум " + modifierDefinitions
                    + " не помещается в runtime capacity " + CombatRuntimeLimits.STAT_MODIFIER_CAPACITY
                );
            }
        }

        private static int CountStatusInstances(IReadOnlyList<StatusDefinition> statuses)
        {
            int count = 0;

            foreach (StatusDefinition status in statuses)
            {
                if (status == null)
                    continue;

                count += status.StackScope == StatusStackScope.Global
                    ? GLOBAL_STATUS_INSTANCES
                    : status.MaximumSourceInstances;
            }

            return count;
        }

        private static int CountModifiers(CombatCatalogData data)
        {
            int count = 0;

            foreach (AbilityDefinition ability in data.Abilities)
                count += CountModifiers(ability?.Effects);

            foreach (StatusDefinition status in data.Statuses)
                count += CountModifiers(status?.PeriodicEffects);

            foreach (ProjectileDefinition projectile in data.Projectiles)
                count += CountModifiers(projectile?.ImpactEffects);

            foreach (ZoneDefinition zone in data.Zones)
                count += CountModifiers(zone?.Effects);

            foreach (EffectSetDefinition effectSet in data.EffectSets)
                count += CountModifiers(effectSet?.Effects);

            return count;
        }

        private static int CountModifiers(IReadOnlyList<CombatEffectData> effects)
        {
            if (effects == null)
                return 0;

            int count = 0;

            foreach (CombatEffectData effect in effects)
            {
                if (effect is ModifyStatCombatEffectData)
                    count++;

            }

            return count;
        }
    }
}
