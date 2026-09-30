using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Проверяет числа и эффекты способностей, статусов, снарядов и зон.</summary>
    public static class CombatDefinitionsValidator
    {
        private const int MIN_CHARGES = 1;
        private const int MIN_STACKS = 1;
        private const int MIN_PERIOD_TICKS = 1;
        private const int MIN_SOURCE_INSTANCES = 1;
        private const int GLOBAL_SCOPE_SOURCE_INSTANCES = 1;

        public static void ValidateAbility(AbilityDefinition ability, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (ability == null)
                return;

            string owner = "Способность " + ability.Id;

            if (ability.Targeting == null)
                errors.Add(owner + ": targeting не задан или потерян");

            if (ability.CooldownTicks < 0)
                errors.Add(owner + ": cooldown не может быть отрицательным");

            if (ability.MaxCharges < MIN_CHARGES)
                errors.Add(owner + ": зарядов не может быть меньше одного");

            bool hasUnrecoverableCharges = ability.MaxCharges > MIN_CHARGES && ability.CooldownTicks <= 0;

            if (hasUnrecoverableCharges)
                errors.Add(owner + ": запас зарядов без отката не восстанавливается");

            bool hasNegativePhase = ability.WindupTicks < 0 || ability.ActiveTicks < 0 || ability.RecoveryTicks < 0;

            if (hasNegativePhase)
                errors.Add(owner + ": длительности фаз не могут быть отрицательными");

            bool hasEffectsWithoutActivePhase = ability.ActiveTicks == 0 && ability.Effects.Count > 0;

            if (hasEffectsWithoutActivePhase)
                errors.Add(owner + ": эффекты не выпустятся без активной фазы");

            // Номер снаряда в ключе предсказания ограничен битами: лишний снаряд получил бы ключ первого.
            bool hasTooManyProjectiles = ProjectileCountOf(ability) > ProjectilePredictionKey.MAX_PROJECTILES_PER_ACTION;

            if (hasTooManyProjectiles)
                errors.Add(owner + ": снарядов больше, чем различает ключ предсказания");

            CombatTargetingValidator.Validate(ability.Targeting, owner, errors);
            CombatEffectsValidator.ValidateRequired(ability.Effects, owner, knownIds, errors);
        }

        public static void ValidateStatus(StatusDefinition status, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (status == null)
                return;

            string owner = "Статус " + status.Id;

            if (status.DurationTicks < 0)
                errors.Add(owner + ": длительность не может быть отрицательной");

            if (status.MaxStacks < MIN_STACKS)
                errors.Add(owner + ": число стаков должно быть не меньше одного");

            if (status.PeriodTicks < MIN_PERIOD_TICKS)
                errors.Add(owner + ": период должен быть не меньше одного тика");

            if (status.MaximumSourceInstances < MIN_SOURCE_INSTANCES)
                errors.Add(owner + ": предел источников должен быть не меньше одного");

            bool isGlobalWithSeveralInstances = status.StackScope == StatusStackScope.Global
                && status.MaximumSourceInstances != GLOBAL_SCOPE_SOURCE_INSTANCES;

            if (isGlobalWithSeveralInstances)
                errors.Add(owner + ": global scope допускает ровно один instance");

            bool hasNoEffects = status.PeriodicEffects.Count == 0 && status.LastingEffects.Count == 0;

            if (hasNoEffects)
                errors.Add(owner + ": нет ни периодических, ни длящихся эффектов");

            CombatEffectsValidator.Validate(status.PeriodicEffects, owner, knownIds, errors);
            LastingEffectsValidator.Validate(status.LastingEffects, owner, knownIds, errors);
        }

        public static void ValidateProjectile(ProjectileDefinition projectile, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (projectile == null)
                return;

            string owner = "Снаряд " + projectile.Id;

            bool hasInvalidFlight = projectile.Speed < 0f
                || projectile.Radius < 0f
                || projectile.LifetimeTicks <= 0
                || projectile.MaxSubstep <= 0f;

            if (hasInvalidFlight)
                errors.Add(owner + ": скорость и радиус не могут быть отрицательными, а срок жизни и подшаг обязаны быть больше нуля");

            CombatEffectsValidator.ValidateRequired(projectile.ImpactEffects, owner, knownIds, errors);
        }

        /// <summary>Проверяет зону: она обязана иметь размер, срок и период.</summary>
        /// <remarks>
        /// Ноль в периоде опаснее прочих опечаток: зона срабатывала бы каждый тик, в тридцать
        /// раз чаще задуманного.
        ///
        /// <b>Пустые списки эффектов у зоны законны</b>, в отличие от способности и снаряда:
        /// облако дыма ничего не делает, оно показывает окно неуязвимости, которое выдал себе
        /// сам исполнитель. Пустым бывает и каждый список по отдельности: у ловушки нет входа.
        /// </remarks>
        public static void ValidateZone(ZoneDefinition zone, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (zone == null)
                return;

            string owner = "Зона " + zone.Id;

            if (zone.Radius <= 0f)
                errors.Add(owner + ": радиус должен быть положительным");

            if (zone.Height <= 0f)
                errors.Add(owner + ": высота должна быть положительной");

            if (zone.LifetimeTicks <= 0)
                errors.Add(owner + ": срок жизни должен быть длиннее нуля тиков");

            if (zone.PeriodTicks <= 0)
                errors.Add(owner + ": период должен быть длиннее нуля тиков");

            if (CombatTargetingValidator.IsTargetLimitOutOfRange(zone.MaxTargets))
                errors.Add(owner + ": max targets вне предела");

            CombatEffectsValidator.Validate(zone.EnterEffects, owner + ", вход", knownIds, errors);
            CombatEffectsValidator.Validate(zone.StayEffects, owner + ", пребывание", knownIds, errors);
        }

        /// <remarks>Пустой набор законен: ответ парирования без эффектов просто ничего не добавляет к погашенному удару.</remarks>
        public static void ValidateEffectSet(EffectSetDefinition effectSet, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (effectSet == null)
                return;

            string owner = "Набор эффектов " + effectSet.Id;

            CombatEffectsValidator.Validate(effectSet.Effects, owner, knownIds, errors);
        }

        /// <summary>Сколько снарядов выпускает способность: по одному на каждый эффект «выпустить снаряд».</summary>
        private static int ProjectileCountOf(AbilityDefinition ability)
        {
            int count = 0;

            foreach (CombatEffectData effect in ability.Effects)
            {
                if (effect is SpawnProjectileCombatEffectData)
                    count++;
            }

            return count;
        }
    }
}
