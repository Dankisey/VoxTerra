using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Проверяет длящиеся эффекты статуса тем же порядком, что и мгновенные.</summary>
    /// <remarks>
    /// Окно парирования в статусе одно: пойманный удар снимает статус целиком, и второе окно
    /// ушло бы вместе с первым, так ничего и не поймав.
    /// </remarks>
    public static class LastingEffectsValidator
    {
        private const float MAX_LIFESTEAL_FRACTION = 1f;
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
            switch (effect)
            {
                case ModifyStatLastingEffectData modifier:
                    CombatEffectsValidator.ValidateReference(modifier.Stat, "стат", owner, knownIds.Stats, errors);
                    break;

                case ParryWindowLastingEffectData parryWindow:
                    if (parryWindow.Reply != null)
                        CombatEffectsValidator.ValidateReference(parryWindow.Reply, "ответ парирования", owner, knownIds.EffectSets, errors);

                    break;

                case LifestealLastingEffectData lifesteal:
                    ValidateLifesteal(lifesteal, index, owner, errors);
                    break;

                // Проверять нечего: чисел и ссылок нет. Ветки нужны, потому что
                // «длящийся эффект неизвестного типа» — это ошибка, а не пропуск.
                case InvulnerabilityLastingEffectData _:
                case InvisibilityLastingEffectData _:
                    break;

                default:
                    errors.Add(owner + ": длящийся эффект " + index + " неизвестного типа");
                    break;
            }
        }

        private static void ValidateLifesteal(LifestealLastingEffectData lifesteal, int index, string owner, List<string> errors)
        {
            bool isFractionOutOfRange = lifesteal.Fraction < 0f || lifesteal.Fraction > MAX_LIFESTEAL_FRACTION;

            if (isFractionOutOfRange)
                errors.Add(owner + ": доля lifesteal " + index + " должна быть от нуля до единицы");
        }
    }
}
