using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Проверяет список атомарных эффектов и ссылки из них на другие определения.</summary>
    public static class CombatEffectsValidator
    {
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

                case SpawnProjectileCombatEffectData spawnProjectile:
                    ValidateReference(spawnProjectile.Projectile, "снаряд", owner, knownIds.Projectiles, errors);
                    break;

                case KnockbackCombatEffectData knockback:
                    ValidateKnockback(knockback, index, owner, errors);
                    break;

                case SpawnZoneCombatEffectData spawnZone:
                    ValidateReference(spawnZone.Zone, "зону", owner, knownIds.Zones, errors);
                    break;

                case StaggerCombatEffectData stagger:
                    if (stagger.DurationTicks < 0)
                        errors.Add(owner + ": длительность stagger " + index + " не может быть отрицательной");

                    break;

                case DispelStatusCombatEffectData dispel:
                    ValidateReference(dispel.Status, "статус", owner, knownIds.Statuses, errors);
                    break;

                // Выстрел из заряда выпускает только инструкция действия с зарядом, и проверяет его
                // проверка действия. Здесь — статус, зона, снаряд или набор, где он не сработал бы никогда.
                case ChargedShotCombatEffectData _:
                    errors.Add(owner + ": выстрел из заряда " + index + " живёт только в инструкции действия с зарядом");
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

        /// <summary>Числа и снаряд выстрела из заряда: скорость и сила растут от слабейшего заряда к полному.</summary>
        public static void ValidateChargedShot(ChargedShotCombatEffectData shot, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            bool hasInvalidCurves = shot.MinSpeed < 0f
                || shot.MaxSpeed < shot.MinSpeed
                || shot.MinDamageMultiplier < 0f
                || shot.MaxDamageMultiplier < shot.MinDamageMultiplier;

            if (hasInvalidCurves)
                errors.Add(owner + ": неверные кривые скорости или урона выстрела из заряда " + index);

            ValidateReference(shot.Projectile, "снаряд", owner, knownIds.Projectiles, errors);
        }

        private static void ValidateKnockback(KnockbackCombatEffectData knockback, int index, string owner, List<string> errors)
        {
            if (knockback.Force < 0f)
                errors.Add(owner + ": сила knockback " + index + " не может быть отрицательной");

            if (knockback.LiftShare < 0f)
                errors.Add(owner + ": вертикаль knockback " + index + " не может быть отрицательной");
        }
    }
}
