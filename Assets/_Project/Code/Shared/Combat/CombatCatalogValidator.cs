using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Проверяет целостность симуляционного контента до старта сетевой сессии.</summary>
    /// <remarks>
    /// Здесь только порядок проверок и общие таблицы каталога. Проверки определений разложены
    /// по исполнителям: <see cref="CombatDefinitionsValidator"/>, <see cref="CombatActionValidator"/>, <see cref="CombatWeaponValidator"/>,
    /// <see cref="CombatEffectsValidator"/>, <see cref="LastingEffectsValidator"/>, <see cref="CombatRuntimeCapacityValidator"/>
    /// и <see cref="CombatStatusCycleValidator"/>.
    /// </remarks>
    public static class CombatCatalogValidator
    {
        private const ushort RESERVED_ID = 0;

        public static bool TryValidate(CombatCatalogData data, CombatAimParams aim, List<string> errors)
        {
            int errorCountBefore = errors.Count;

            if (data == null)
            {
                errors.Add("Боевой каталог не задан");

                return false;
            }

            ValidateAim(aim, errors);

            CombatCatalogKnownIds knownIds = CollectKnownIds(data, errors);
            ValidateDodge(data.Dodge, knownIds, errors);
            ValidateHealth(data.Health, knownIds, errors);
            ValidateStatDefinitions(data.Stats, errors);

            foreach (AbilityDefinition ability in data.Abilities)
                CombatDefinitionsValidator.ValidateAbility(ability, knownIds, errors);

            foreach (CombatActionDefinition action in data.Actions)
                CombatActionValidator.Validate(action, OwnerOf(action), knownIds, errors);

            foreach (StatusDefinition status in data.Statuses)
                CombatDefinitionsValidator.ValidateStatus(status, knownIds, errors);

            foreach (WeaponDefinition weapon in data.Weapons)
                CombatWeaponValidator.Validate(weapon, knownIds, errors);

            foreach (ProjectileDefinition projectile in data.Projectiles)
                CombatDefinitionsValidator.ValidateProjectile(projectile, knownIds, errors);

            foreach (ZoneDefinition zone in data.Zones)
                CombatDefinitionsValidator.ValidateZone(zone, knownIds, errors);

            foreach (EffectSetDefinition effectSet in data.EffectSets)
                CombatDefinitionsValidator.ValidateEffectSet(effectSet, knownIds, errors);

            CombatStatusCycleValidator.Validate(data.Statuses, errors);
            CombatRuntimeCapacityValidator.Validate(data, errors);

            return errors.Count == errorCountBefore;
        }

        /// <remarks>
        /// Номера способностей и оружия проверяются на повторы тем же проходом, но в контекст
        /// не попадают: внутри каталога на них не ссылается ни одно определение. Номера ударов
        /// и способностей делят одно пространство — состояние действия находит любое из них одним
        /// поиском, — поэтому повтор между списками тоже ошибка.
        /// </remarks>
        private static CombatCatalogKnownIds CollectKnownIds(CombatCatalogData data, List<string> errors)
        {
            HashSet<ushort> statusIds = ValidateIds(data.Statuses, "Статус", errors);
            HashSet<ushort> statIds = ValidateIds(data.Stats, "Стат", errors);
            HashSet<ushort> damageTypeIds = ValidateIds(data.DamageTypes, "Тип урона", errors);
            HashSet<ushort> projectileIds = ValidateIds(data.Projectiles, "Снаряд", errors);
            HashSet<ushort> zoneIds = ValidateIds(data.Zones, "Зона", errors);
            HashSet<ushort> effectSetIds = ValidateIds(data.EffectSets, "Набор эффектов", errors);
            HashSet<ushort> actionIds = ValidateIds(data.Actions, "Боевое действие", errors);
            HashSet<ushort> abilityIds = ValidateIds(data.Abilities, "Способность", errors);
            ValidateIds(data.Weapons, "Оружие", errors);
            ValidateSharedActionIds(actionIds, abilityIds, errors);

            return new CombatCatalogKnownIds(statusIds, statIds, damageTypeIds, projectileIds, zoneIds, effectSetIds, actionIds);
        }

        private static void ValidateSharedActionIds(HashSet<ushort> actionIds, HashSet<ushort> abilityIds, List<string> errors)
        {
            foreach (ushort id in actionIds)
            {
                if (abilityIds.Contains(id))
                    errors.Add("Боевое действие " + id + ": номер уже занят способностью");
            }
        }

        private static string OwnerOf(CombatActionDefinition action)
        {
            return "Боевое действие " + CombatDefinition.IdOf(action);
        }

        private static void ValidateAim(CombatAimParams aim, List<string> errors)
        {
            bool hasInvalidZoomRange = aim.MinZoom < 0f || aim.MaxZoom < aim.MinZoom;

            if (hasInvalidZoomRange)
                errors.Add("Боевой прицел: неверный диапазон zoom");

            if (aim.CollisionMargin < 0f)
                errors.Add("Боевой прицел: collision margin не может быть отрицательным");

            if (aim.CollisionProbeRadius < 0f)
                errors.Add("Прицел: радиус щупа камеры не может быть отрицательным");
        }

        private static void ValidateDodge(DodgeDefinition dodge, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (dodge.DurationTicks < 0)
                errors.Add("Рывок: длительность не может быть отрицательной");

            ValidateDodgeIframes(dodge, knownIds, errors);

            bool hasInvalidSpeedOrStamina = dodge.Speed < 0f
                || dodge.StaminaMax < 0f
                || dodge.StaminaCost < 0f
                || dodge.StaminaCost > dodge.StaminaMax;

            if (hasInvalidSpeedOrStamina)
                errors.Add("Рывок: неверные скорость или стамина");

            bool hasInvalidStaminaRegen = dodge.StaminaRegenPerTick < 0f || dodge.StaminaRegenBlockTicks < 0;

            if (hasInvalidStaminaRegen)
                errors.Add("Рывок: неверная регенерация стамины");
        }

        /// <remarks>
        /// Кадры рывка — статус: он обязан быть в каталоге и кончаться не позже самого рывка.
        /// Пустая ссылка законна — такой рывок просто не защищает.
        /// </remarks>
        private static void ValidateDodgeIframes(DodgeDefinition dodge, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (dodge.IframeStartTick < 0)
                errors.Add("Рывок: кадры неуязвимости не могут начинаться до рывка");

            StatusDefinition iframes = dodge.IframeStatus;

            if (iframes == null)
                return;

            CombatEffectsValidator.ValidateReference(iframes, "статус кадров неуязвимости", "Рывок", knownIds.Statuses, errors);

            bool isEndless = iframes.DurationTicks == 0;
            bool outlivesDodge = isEndless || dodge.IframeStartTick + iframes.DurationTicks > dodge.DurationTicks;

            if (outlivesDodge)
                errors.Add("Рывок: кадры неуязвимости не могут длиться дольше самого рывка");
        }

        /// <remarks>Защита появления — статус; пустая ссылка законна, такой игрок появляется без защиты.</remarks>
        private static void ValidateHealth(HealthDefinition health, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            bool hasInvalidPool = health.MaxHealth <= 0f || health.RegenPerTick < 0f;

            if (hasInvalidPool)
                errors.Add("Здоровье: неверные максимум или регенерация");

            bool hasNegativeDuration = health.RegenDelayTicks < 0 || health.RespawnTicks < 0;

            if (hasNegativeDuration)
                errors.Add("Здоровье: длительности не могут быть отрицательными");

            if (health.SpawnProtectionStatus != null)
                CombatEffectsValidator.ValidateReference(health.SpawnProtectionStatus, "статус защиты появления", "Здоровье", knownIds.Statuses, errors);
        }

        private static HashSet<ushort> ValidateIds<T>(IReadOnlyList<T> definitions, string kind, List<string> errors)
            where T : CombatDefinition
        {
            HashSet<ushort> ids = new HashSet<ushort>();

            for (int i = 0; i < definitions.Count; i++)
            {
                T definition = definitions[i];
                ushort id = CombatDefinition.IdOf(definition);

                if (definition == null)
                {
                    errors.Add(kind + " " + i + ": пустая ссылка");

                    continue;
                }

                if (id == RESERVED_ID)
                    errors.Add(kind + " " + i + ": ноль зарезервирован");
                else if (ids.Add(id) == false)
                    errors.Add(kind + " " + id + ": идентификатор уже занят");
            }

            return ids;
        }

        private static void ValidateStatDefinitions(IReadOnlyList<StatDefinition> stats, List<string> errors)
        {
            if (stats.Count > CombatRuntimeLimits.STAT_CAPACITY)
                errors.Add("Статы: каталог не помещается в runtime capacity " + CombatRuntimeLimits.STAT_CAPACITY);

            HashSet<CombatStatKind> kinds = new HashSet<CombatStatKind>();

            foreach (StatDefinition stat in stats)
            {
                bool hasKind = stat != null && stat.Kind != CombatStatKind.None;

                if (hasKind && kinds.Add(stat.Kind) == false)
                    errors.Add("Статы: kind " + stat.Kind + " задан больше одного раза");
            }
        }
    }
}
