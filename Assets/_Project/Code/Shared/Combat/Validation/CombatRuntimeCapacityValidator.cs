using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.LastingEffects;

namespace _Project.Code.Shared.Combat.Validation
{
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

            int modifiers = CountModifiers(data.Statuses);

            if (modifiers > CombatRuntimeLimits.STAT_MODIFIER_CAPACITY)
            {
                errors.Add(
                    "Модификаторы: достижимый максимум " + modifiers
                    + " не помещается в runtime capacity " + CombatRuntimeLimits.STAT_MODIFIER_CAPACITY
                );
            }
        }

        private static int CountStatusInstances(IReadOnlyList<StatusDefinition> statuses)
        {
            int count = 0;

            foreach (StatusDefinition status in statuses)
            {
                if (status != null)
                    count += InstancesOf(status);
            }

            return count;
        }

        private static int CountModifiers(IReadOnlyList<StatusDefinition> statuses)
        {
            int count = 0;

            foreach (StatusDefinition status in statuses)
            {
                if (status != null)
                    count += InstancesOf(status) * CountModifiers(status.LastingEffects);
            }

            return count;
        }

        private static int InstancesOf(StatusDefinition status)
        {
            return status.StackScope == StatusStackScope.Global
                ? GLOBAL_STATUS_INSTANCES
                : status.MaximumSourceInstances;
        }

        private static int CountModifiers(IReadOnlyList<LastingEffectData> effects)
        {
            int count = 0;

            foreach (LastingEffectData effect in effects)
            {
                if (effect is ModifyStatLastingEffectData)
                    count++;
            }

            return count;
        }
    }
}
