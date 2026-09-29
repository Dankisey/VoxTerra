using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Проверяет список атомарных эффектов и ссылки из них на другие определения.</summary>
    public static class CombatEffectsValidator
    {
        private const float MAX_LIFESTEAL_FRACTION = 1f;

        public static void ValidateRequired(
            IReadOnlyList<CombatEffectData> effects,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            if (effects.Count == 0)
                errors.Add(owner + ": список эффектов пуст");

            Validate(effects, owner, knownIds, errors);
        }

        public static void Validate(
            IReadOnlyList<CombatEffectData> effects,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            for (int i = 0; i < effects.Count; i++)
            {
                CombatEffectData effect = effects[i];

                if (effect == null)
                {
                    errors.Add(owner + ": эффект " + i + " потерян или не задан");

                    continue;
                }

                ValidateEffect(effect, i, owner, knownIds, errors);
            }
        }

        /// <summary>Парирование выдаётся только способностью: ответ атакующему ищут по её номеру.</summary>
        /// <remarks>
        /// Окно помнит номер способности и номер эффекта в ней. Выдай его статус, зона или удар
        /// оружия — номер указал бы на чужую способность, и ответ пришёл бы не тот или никакой.
        /// </remarks>
        public static void RejectParry(IReadOnlyList<CombatEffectData> effects, string owner, List<string> errors)
        {
            foreach (CombatEffectData effect in effects)
            {
                if (effect is GrantParryCombatEffectData)
                    errors.Add(owner + ": парирование выдаётся только способностью");
            }
        }

        /// <summary>
        /// Проверяет ссылку на другое определение: она заполнена и это определение
        /// перечислено в каталоге. Вид пишется в винительном падеже: «ссылка на зону».
        /// </summary>
        /// <remarks>
        /// Вторая половина главная. Ассет, на который сослались, но забыли добавить в списки
        /// каталога, существует в редакторе и не существует для сети: по номеру его не найдут,
        /// и в хэш он не попадёт. Снаружи это способность, которая просто ничего не делает.
        /// </remarks>
        public static void ValidateReference(
            CombatDefinition definition,
            string kind,
            string owner,
            HashSet<ushort> knownIds,
            List<string> errors
        )
        {
            if (definition == null)
            {
                errors.Add(owner + ": не задана ссылка на " + kind);

                return;
            }

            if (knownIds.Contains(definition.Id) == false)
                errors.Add(owner + ": ссылка на " + kind + " " + definition.Id + " не перечислена в каталоге");
        }

        private static void ValidateEffect(
            CombatEffectData effect,
            int index,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            switch (effect)
            {
                case DamageCombatEffectData damage:
                    if (damage.Amount < 0f)
                        errors.Add(owner + ": урон " + index + " не может быть отрицательным");

                    ValidateReference(damage.DamageType, "тип урона", owner, knownIds.DamageTypes, errors);
                    break;

                case HealCombatEffectData heal:
                    if (heal.Amount < 0f)
                        errors.Add(owner + ": лечение " + index + " не может быть отрицательным");

                    break;

                case ApplyStatusCombatEffectData applyStatus:
                    if (applyStatus.Potency < 0f)
                        errors.Add(owner + ": potency статуса " + index + " не может быть отрицательной");

                    ValidateReference(applyStatus.Status, "статус", owner, knownIds.Statuses, errors);
                    break;

                case ModifyStatCombatEffectData modifier:
                    if (modifier.DurationTicks < 0)
                        errors.Add(owner + ": длительность модификатора " + index + " не может быть отрицательной");

                    ValidateReference(modifier.Stat, "стат", owner, knownIds.Stats, errors);
                    break;

                case SpawnProjectileCombatEffectData spawnProjectile:
                    ValidateReference(spawnProjectile.Projectile, "снаряд", owner, knownIds.Projectiles, errors);
                    break;

                case KnockbackCombatEffectData knockback:
                    ValidateKnockback(knockback, index, owner, errors);
                    break;

                case GrantParryCombatEffectData parry:
                    ValidateParry(parry, index, owner, knownIds, errors);
                    break;

                case SpawnZoneCombatEffectData spawnZone:
                    ValidateReference(spawnZone.Zone, "зону", owner, knownIds.Zones, errors);
                    break;

                case GrantInvulnerabilityCombatEffectData invulnerability:
                    if (invulnerability.DurationTicks <= 0)
                        errors.Add(owner + ": неуязвимость " + index + " должна длиться дольше нуля тиков");

                    break;

                case GrantInvisibilityCombatEffectData invisibility:
                    if (invisibility.DurationTicks <= 0)
                        errors.Add(owner + ": невидимость " + index + " должна длиться дольше нуля тиков");

                    break;

                case StaggerCombatEffectData stagger:
                    if (stagger.DurationTicks < 0)
                        errors.Add(owner + ": длительность stagger " + index + " не может быть отрицательной");

                    break;

                case LifestealCombatEffectData lifesteal:
                    ValidateLifesteal(lifesteal, index, owner, errors);
                    break;

                case DispelStatusCombatEffectData dispel:
                    ValidateReference(dispel.Status, "статус", owner, knownIds.Statuses, errors);
                    break;

                // Проверять нечего: у очистки нет ни ссылок, ни чисел. Ветка нужна,
                // потому что «эффект неизвестного типа» — это ошибка, а не пропуск.
                case CleanseCombatEffectData _:
                    break;

                default:
                    errors.Add(owner + ": эффект " + index + " неизвестного типа");
                    break;
            }
        }

        private static void ValidateKnockback(KnockbackCombatEffectData knockback, int index, string owner, List<string> errors)
        {
            if (knockback.Force < 0f)
                errors.Add(owner + ": сила knockback " + index + " не может быть отрицательной");

            if (knockback.LiftShare < 0f)
                errors.Add(owner + ": вертикаль knockback " + index + " не может быть отрицательной");
        }

        /// <remarks>Пустой ответ законен: такое парирование просто гасит удар.</remarks>
        private static void ValidateParry(
            GrantParryCombatEffectData parry,
            int index,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            if (parry.DurationTicks <= 0)
                errors.Add(owner + ": окно парирования " + index + " должно быть длиннее нуля тиков");

            string replyOwner = owner + ", ответ парирования " + index;

            Validate(parry.ReplyEffects, replyOwner, knownIds, errors);
            RejectParry(parry.ReplyEffects, replyOwner, errors);
        }

        private static void ValidateLifesteal(LifestealCombatEffectData lifesteal, int index, string owner, List<string> errors)
        {
            if (lifesteal.DurationTicks <= 0)
                errors.Add(owner + ": окно lifesteal " + index + " должно быть длиннее нуля тиков");

            bool isFractionOutOfRange = lifesteal.Fraction < 0f || lifesteal.Fraction > MAX_LIFESTEAL_FRACTION;

            if (isFractionOutOfRange)
                errors.Add(owner + ": доля lifesteal " + index + " должна быть от нуля до единицы");
        }
    }
}
