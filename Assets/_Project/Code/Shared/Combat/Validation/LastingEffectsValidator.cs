using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.LastingEffects;

namespace _Project.Code.Shared.Combat.Validation
{
    /// <summary>Проверяет длящиеся эффекты статуса тем же порядком, что и мгновенные.</summary>
    /// <remarks>
    /// Окно парирования в статусе одно: пойманный удар снимает статус целиком, и второе окно
    /// ушло бы вместе с первым, так ничего и не поймав.
    /// </remarks>
    public static class LastingEffectsValidator
    {
        private const int MAX_PARRY_WINDOWS = 1;

        public static void Validate(
            IReadOnlyList<LastingEffectData> effects,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            int parryWindowCount = 0;

            for (int index = 0; index < effects.Count; index++)
            {
                LastingEffectData effect = effects[index];

                if (effect == null)
                {
                    errors.Add(owner + ": длящийся эффект " + index + " потерян или не задан");

                    continue;
                }

                if (effect is ParryWindowLastingEffectData)
                    parryWindowCount++;

                ValidateEffect(effect, index, owner, knownIds, errors);
            }

            if (parryWindowCount > MAX_PARRY_WINDOWS)
                errors.Add(owner + ": в одном статусе больше одного окна парирования");
        }

        private static void ValidateEffect(
            LastingEffectData effect,
            int index,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            if (LastingEffectModules.Default.TryGet(effect.GetType(), out LastingEffectModule module))
                module.Validate(effect, index, owner, knownIds, errors);
            else
                errors.Add(owner + ": длящийся эффект " + index + " неизвестного типа");
        }
    }
}
