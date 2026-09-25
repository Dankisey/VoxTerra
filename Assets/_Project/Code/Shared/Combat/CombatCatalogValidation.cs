using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Целостность симуляционного контента до старта сетевой сессии.</summary>
    public static class CombatCatalogValidation
    {
        public static bool TryValidate(CombatCatalogData data, CombatAimParams aim, List<string> errors)
        {
            int countBefore = errors.Count;

            if (data == null)
            {
                errors.Add("Боевой каталог не задан");

                return false;
            }

            ValidateAim(aim, errors);
            ValidateDodge(data.Dodge, errors);
            ValidateHealth(data.Health, errors);
            HashSet<ushort> statusIds = ValidateIds(data.Statuses, "Статус", errors);
            HashSet<ushort> statIds = ValidateIds(data.Stats, "Стат", errors);
            HashSet<ushort> damageTypeIds = ValidateIds(data.DamageTypes, "Тип урона", errors);
            HashSet<ushort> projectileIds = ValidateIds(data.Projectiles, "Снаряд", errors);
            HashSet<ushort> zoneIds = ValidateIds(data.Zones, "Зона", errors);
            ValidateIds(data.Abilities, "Способность", errors);
            ValidateIds(data.Weapons, "Оружие", errors);
            ValidateStatDefinitions(data.Stats, errors);

            for (int i = 0; i < data.Abilities.Count; i++)
                ValidateAbility(data.Abilities[i], statusIds, statIds, damageTypeIds, projectileIds, errors);

            for (int i = 0; i < data.Statuses.Count; i++)
                ValidateStatus(data.Statuses[i], statusIds, statIds, damageTypeIds, projectileIds, errors);

            for (int i = 0; i < data.Weapons.Count; i++)
                ValidateWeapon(data.Weapons[i], statusIds, statIds, damageTypeIds, projectileIds, errors);

            for (int i = 0; i < data.Projectiles.Count; i++)
                ValidateProjectile(data.Projectiles[i], statusIds, statIds, damageTypeIds, projectileIds, errors);

            for (int i = 0; i < data.Zones.Count; i++)
                ValidateZone(data.Zones[i], statusIds, statIds, damageTypeIds, projectileIds, errors);

            ValidateStatusCycles(data.Statuses, errors);
            ValidateRuntimeCapacities(data, errors);

            return errors.Count == countBefore;
        }

        private static void ValidateAim(CombatAimParams aim, List<string> errors)
        {
            if (aim.MinZoom < 0f || aim.MaxZoom < aim.MinZoom)
                errors.Add("Боевой прицел: неверный диапазон zoom");

            if (aim.CollisionMargin < 0f)
                errors.Add("Боевой прицел: collision margin не может быть отрицательным");

            if (aim.CollisionProbeRadius < 0f)
                errors.Add("Прицел: радиус щупа камеры не может быть отрицательным");
        }

        private static void ValidateDodge(DodgeDefinition dodge, List<string> errors)
        {
            if (dodge.DurationTicks < 0)
                errors.Add("Рывок: длительность не может быть отрицательной");

            if (dodge.IframeStartTick < 0 || dodge.IframeEndTick < dodge.IframeStartTick || dodge.IframeEndTick > dodge.DurationTicks)
                errors.Add("Рывок: неверный диапазон кадров неуязвимости");

            if (dodge.Speed < 0f || dodge.StaminaMax < 0f || dodge.StaminaCost < 0f || dodge.StaminaCost > dodge.StaminaMax)
                errors.Add("Рывок: неверные скорость или стамина");

            if (dodge.StaminaRegenPerTick < 0f || dodge.StaminaRegenBlockTicks < 0)
                errors.Add("Рывок: неверная регенерация стамины");
        }

        private static void ValidateHealth(HealthDefinition health, List<string> errors)
        {
            if (health.MaxHealth <= 0f || health.RegenPerTick < 0f)
                errors.Add("Здоровье: неверные максимум или регенерация");

            if (health.RegenDelayTicks < 0 || health.RespawnTicks < 0 || health.SpawnProtectionTicks < 0)
                errors.Add("Здоровье: длительности не могут быть отрицательными");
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

                if (id == 0)
                    errors.Add(kind + " " + i + ": ноль зарезервирован");
                else if (ids.Add(id) == false)
                    errors.Add(kind + " " + id + ": идентификатор уже занят");
            }

            return ids;
        }

        private static void ValidateAbility(
            AbilityDefinition ability,
            HashSet<ushort> statusIds,
            HashSet<ushort> statIds,
            HashSet<ushort> damageTypeIds,
            HashSet<ushort> projectileIds,
            List<string> errors)
        {
            if (ability == null)
                return;

            if (ability.Targeting == null)
                errors.Add("Способность " + ability.Id + ": targeting не задан или потерян");

            if (ability.CooldownTicks < 0)
                errors.Add("Способность " + ability.Id + ": cooldown не может быть отрицательным");

            if (ability.MaxCharges < 1)
                errors.Add("Способность " + ability.Id + ": зарядов не может быть меньше одного");

            if (ability.MaxCharges > 1 && ability.CooldownTicks <= 0)
                errors.Add("Способность " + ability.Id + ": запас зарядов без отката не восстанавливается");

            if (ability.WindupTicks < 0 || ability.ActiveTicks < 0 || ability.RecoveryTicks < 0)
                errors.Add("Способность " + ability.Id + ": длительности фаз не могут быть отрицательными");

            if (ability.ActiveTicks == 0 && ability.Effects.Count > 0)
                errors.Add("Способность " + ability.Id + ": эффекты не выпустятся без активной фазы");

            ValidateTargeting(ability.Targeting, "Способность " + ability.Id, errors);

            ValidateEffects(ability.Effects, "Способность " + ability.Id, statusIds, statIds, damageTypeIds, projectileIds, errors);
        }

        private static void ValidateStatus(
            StatusDefinition status,
            HashSet<ushort> statusIds,
            HashSet<ushort> statIds,
            HashSet<ushort> damageTypeIds,
            HashSet<ushort> projectileIds,
            List<string> errors)
        {
            if (status == null)
                return;

            if (status.DurationTicks < 0)
                errors.Add("Статус " + status.Id + ": длительность не может быть отрицательной");

            if (status.MaxStacks < 1)
                errors.Add("Статус " + status.Id + ": число стаков должно быть не меньше одного");

            if (status.PeriodTicks < 1)
                errors.Add("Статус " + status.Id + ": период должен быть не меньше одного тика");

            if (status.MaximumSourceInstances < 1)
                errors.Add("Статус " + status.Id + ": предел источников должен быть не меньше одного");

            if (status.StackScope == StatusStackScope.Global && status.MaximumSourceInstances != 1)
                errors.Add("Статус " + status.Id + ": global scope допускает ровно один instance");

            ValidateEffects(status.PeriodicEffects, "Статус " + status.Id, statusIds, statIds, damageTypeIds, projectileIds, errors);
        }

        private static void ValidateWeapon(
            WeaponDefinition weapon,
            HashSet<ushort> statusIds,
            HashSet<ushort> statIds,
            HashSet<ushort> damageTypeIds,
            HashSet<ushort> projectileIds,
            List<string> errors)
        {
            if (weapon == null)
                return;

            if (weapon is BowWeaponDefinition bow)
            {
                ValidateBow(bow, weapon.Id, projectileIds, errors);

                return;
            }

            MeleeWeaponDefinition melee = weapon as MeleeWeaponDefinition;

            if (melee == null)
            {
                errors.Add("Оружие " + weapon.Id + ": неизвестный вид оружия");

                return;
            }

            if (melee.Actions.Count == 0)
                errors.Add("Оружие " + weapon.Id + ": нет базовых действий");

            for (int i = 0; i < melee.Actions.Count; i++)
            {
                CombatActionTiming action = melee.Actions[i];

                if (action == null)
                {
                    errors.Add("Оружие " + weapon.Id + ": пустое действие " + i);

                    continue;
                }

                if (action.WindupTicks < 0 || action.ActiveTicks <= 0
                    || action.RecoveryTicks < 0 || action.FinishTicks < 0)
                {
                    errors.Add("Оружие " + weapon.Id + ": неверные фазы действия " + i);
                }

                // Окно шире фиксации означало бы следующий удар раньше, чем персонаж пришёл
                // в финальную позу, — то есть невидимую фиксацию, ради которой её и завели.
                if (action.ContinueWindowTicks < 0 || action.ContinueWindowTicks > action.FinishTicks)
                    errors.Add("Оружие " + weapon.Id + ": окно продолжения вне фиксации в действии " + i);

                ValidateHitShape(action.HitShape, action.Effects, "Оружие " + weapon.Id + ", действие " + i, errors);

                ValidateEffects(action.Effects, "Оружие " + weapon.Id + ", действие " + i,
                    statusIds, statIds, damageTypeIds, projectileIds, errors);
            }
        }

        private static void ValidateBow(
            BowWeaponDefinition bow,
            ushort weaponId,
            HashSet<ushort> projectileIds,
            List<string> errors)
        {
            if (bow == null)
            {
                errors.Add("Оружие " + weaponId + ": настройки лука не заданы");

                return;
            }

            if (bow.MinDrawTicks < 0 || bow.MaxDrawTicks < bow.MinDrawTicks
                || bow.ReleaseTicks < 0 || bow.RecoveryTicks < 0)
            {
                errors.Add("Оружие " + weaponId + ": неверные тики натяжения или выпуска");
            }

            if (bow.MovementMultiplier < 0f || bow.MovementMultiplier > 1f
                || bow.MinSpeed < 0f || bow.MaxSpeed < bow.MinSpeed
                || bow.MinDamageMultiplier < 0f || bow.MaxDamageMultiplier < bow.MinDamageMultiplier)
            {
                errors.Add("Оружие " + weaponId + ": неверные кривые скорости или урона лука");
            }

            ValidateReference(bow.Projectile, "снаряд", "Оружие " + weaponId, projectileIds, errors);
        }

        private static void ValidateHitShape(
            CombatHitShapeDefinition hitShape,
            IReadOnlyList<CombatEffectData> effects,
            string owner,
            List<string> errors)
        {
            bool hasDamage = false;

            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i] is DamageCombatEffectData)
                    hasDamage = true;
            }

            if (hasDamage == false || hitShape == null)
                return;

            if (hitShape.Radius <= 0f || hitShape.Height < 0f || hitShape.DamageMultiplier < 0f)
                errors.Add(owner + ": неверные размеры или множитель фигуры попадания");

            if (hitShape.Type == CombatHitShapeType.YawSector
                && (hitShape.HalfAngleDegrees <= 0f || hitShape.HalfAngleDegrees > 180f))
            {
                errors.Add(owner + ": неверный угол сектора попадания");
            }
        }

        private static void ValidateProjectile(
            ProjectileDefinition projectile,
            HashSet<ushort> statusIds,
            HashSet<ushort> statIds,
            HashSet<ushort> damageTypeIds,
            HashSet<ushort> projectileIds,
            List<string> errors)
        {
            if (projectile == null)
                return;

            if (projectile.Speed < 0f || projectile.Radius < 0f
                || projectile.LifetimeTicks <= 0 || projectile.MaxSubstep <= 0f)
            errors.Add("Снаряд " + projectile.Id + ": скорость и радиус не могут быть отрицательными");

            ValidateEffects(projectile.ImpactEffects, "Снаряд " + projectile.Id, statusIds, statIds, damageTypeIds, projectileIds, errors);
        }

        private static void ValidateEffects(
            IReadOnlyList<CombatEffectData> effects,
            string owner,
            HashSet<ushort> statusIds,
            HashSet<ushort> statIds,
            HashSet<ushort> damageTypeIds,
            HashSet<ushort> projectileIds,
            List<string> errors,
            bool required = true)
        {
            if (required && effects.Count == 0)
                errors.Add(owner + ": список эффектов пуст");

            for (int i = 0; i < effects.Count; i++)
            {
                CombatEffectData effect = effects[i];

                if (effect == null)
                {
                    errors.Add(owner + ": эффект " + i + " потерян или не задан");

                    continue;
                }

                if (effect is DamageCombatEffectData damage)
                {
                    if (damage.Amount < 0f)
                        errors.Add(owner + ": урон " + i + " не может быть отрицательным");

                    ValidateReference(damage.DamageType, "тип урона", owner, damageTypeIds, errors);
                }
                else if (effect is HealCombatEffectData heal)
                {
                    if (heal.Amount < 0f)
                        errors.Add(owner + ": лечение " + i + " не может быть отрицательным");
                }
                else if (effect is ApplyStatusCombatEffectData applyStatus)
                {
                    if (applyStatus.Potency < 0f)
                        errors.Add(owner + ": potency статуса " + i + " не может быть отрицательной");

                    ValidateReference(applyStatus.Status, "статус", owner, statusIds, errors);
                }
                else if (effect is ModifyStatCombatEffectData modifier)
                {
                    if (modifier.DurationTicks < 0)
                        errors.Add(owner + ": длительность модификатора " + i + " не может быть отрицательной");

                    ValidateReference(modifier.Stat, "стат", owner, statIds, errors);
                }
                else if (effect is SpawnProjectileCombatEffectData projectile)
                {
                    ValidateReference(projectile.Projectile, "снаряд", owner, projectileIds, errors);
                }
                else if (effect is KnockbackCombatEffectData knockback)
                {
                    if (knockback.Force < 0f)
                        errors.Add(owner + ": сила knockback " + i + " не может быть отрицательной");

                    if (knockback.LiftShare < 0f)
                        errors.Add(owner + ": вертикаль knockback " + i + " не может быть отрицательной");
                }
                else if (effect is GrantParryCombatEffectData parry)
                {
                    if (parry.DurationTicks <= 0)
                        errors.Add(owner + ": окно парирования " + i + " должно быть длиннее нуля тиков");

                    if (parry.StaggerTicks < 0)
                        errors.Add(owner + ": сдача парирования " + i + " не может быть отрицательной");
                }
                else if (effect is SpawnZoneCombatEffectData zone)
                {
                    if (zone.Zone == null)
                        errors.Add(owner + ": зона " + i + " не задана");
                }
                else if (effect is GrantInvulnerabilityCombatEffectData invulnerability)
                {
                    if (invulnerability.DurationTicks <= 0)
                        errors.Add(owner + ": неуязвимость " + i + " должна длиться дольше нуля тиков");
                }
                else if (effect is GrantInvisibilityCombatEffectData invisibility)
                {
                    if (invisibility.DurationTicks <= 0)
                        errors.Add(owner + ": невидимость " + i + " должна длиться дольше нуля тиков");
                }
                else if (effect is StaggerCombatEffectData stagger)
                {
                    if (stagger.DurationTicks < 0)
                        errors.Add(owner + ": длительность stagger " + i + " не может быть отрицательной");
                }
                else if (effect is LifestealCombatEffectData lifesteal)
                {
                    if (lifesteal.DurationTicks <= 0)
                        errors.Add(owner + ": окно lifesteal " + i + " должно быть длиннее нуля тиков");

                    if (lifesteal.Fraction < 0f || lifesteal.Fraction > 1f)
                        errors.Add(owner + ": доля lifesteal " + i + " должна быть от нуля до единицы");
                }
                else if (effect is DispelStatusCombatEffectData dispel)
                {
                    ValidateReference(dispel.Status, "статус", owner, statusIds, errors);
                }
                else if (effect is CleanseCombatEffectData)
                {
                    // Проверять нечего: у очистки нет ни ссылок, ни чисел. Ветка нужна,
                    // потому что «эффект неизвестного типа» — это ошибка, а не пропуск.
                }
                else
                {
                    errors.Add(owner + ": эффект " + i + " неизвестного типа");
                }
            }
        }

        private static void ValidateTargeting(CombatTargetingData targeting, string owner, List<string> errors)
        {
            if (targeting == null || targeting is SelfCombatTargetingData)
                return;

            if (targeting is AimPointCombatTargetingData legacyAim)
            {
                if (legacyAim.MaxDistance <= 0f)
                    errors.Add(owner + ": aim distance должен быть положительным");

                return;
            }

            if (targeting is PointFromAimCombatTargetingData aim)
            {
                if (aim.MaxDistance <= 0f)
                    errors.Add(owner + ": aim distance должен быть положительным");

                return;
            }

            if (targeting is DirectionCombatTargetingData direction)
            {
                if (direction.Distance <= 0f)
                    errors.Add(owner + ": direction distance должен быть положительным");

                return;
            }

            if (targeting is RadialAroundSelfCombatTargetingData radial)
            {
                if (radial.Radius <= 0f || radial.MaxTargets < 1 || radial.MaxTargets > CombatRuntimeLimits.TARGET_CAPACITY)
                    errors.Add(owner + ": неверные radius или max targets");

                return;
            }

            if (targeting is TargetsInVolumeCombatTargetingData volume)
            {
                if (volume.Volume == null || volume.MaxTargets < 1 || volume.MaxTargets > CombatRuntimeLimits.TARGET_CAPACITY)
                    errors.Add(owner + ": volume не задан или max targets вне предела");
                else
                    ValidateHitShape(volume.Volume, new CombatEffectData[0], owner + " targeting", errors);

                return;
            }

            errors.Add(owner + ": targeting неизвестного типа");
        }

        /// <summary>Проверяет зону: она обязана иметь размер, срок и период.</summary>
        /// <remarks>
        /// Ноль в периоде опаснее прочих опечаток: зона с ним срабатывала бы каждый тик,
        /// то есть в тридцать раз чаще задуманного, и заметили бы это по мгновенной смерти
        /// того, кто в неё зашёл.
        ///
        /// <b>Пустой список эффектов у зоны законен</b>, в отличие от способности и снаряда.
        /// Зона — единственное, что умеет просто стоять в мире и быть видимым: облако дыма
        /// ничего не делает, оно показывает окно неуязвимости, которое выдал себе сам
        /// исполнитель. Проверять тут нечего, а требовать эффект значило бы просить приписать
        /// дыму механику, которой у него нет.
        /// </remarks>
        private static void ValidateZone(
            ZoneDefinition zone,
            HashSet<ushort> statusIds,
            HashSet<ushort> statIds,
            HashSet<ushort> damageTypeIds,
            HashSet<ushort> projectileIds,
            List<string> errors)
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

            if (zone.MaxTargets < 1 || zone.MaxTargets > CombatRuntimeLimits.TARGET_CAPACITY)
                errors.Add(owner + ": max targets вне предела");

            ValidateEffects(zone.Effects, owner, statusIds, statIds, damageTypeIds, projectileIds, errors, false);
        }

        private static void ValidateStatDefinitions(IReadOnlyList<StatDefinition> stats, List<string> errors)
        {
            if (stats.Count > CombatRuntimeLimits.STAT_CAPACITY)
                errors.Add("Статы: каталог не помещается в runtime capacity " + CombatRuntimeLimits.STAT_CAPACITY);

            HashSet<CombatStatKind> kinds = new HashSet<CombatStatKind>();

            for (int index = 0; index < stats.Count; index++)
            {
                StatDefinition stat = stats[index];

                if (stat == null || stat.Kind == CombatStatKind.None)
                    continue;

                if (kinds.Add(stat.Kind) == false)
                    errors.Add("Статы: kind " + stat.Kind + " задан больше одного раза");
            }
        }

        private static void ValidateRuntimeCapacities(CombatCatalogData data, List<string> errors)
        {
            int statusInstances = 0;

            for (int index = 0; index < data.Statuses.Count; index++)
            {
                StatusDefinition status = data.Statuses[index];

                if (status == null)
                    continue;

                statusInstances += status.StackScope == StatusStackScope.Global
                    ? 1
                    : status.MaximumSourceInstances;
            }

            if (statusInstances > CombatRuntimeLimits.STATUS_CAPACITY)
            {
                errors.Add(
                    "Статусы: достижимый максимум " + statusInstances
                    + " не помещается в runtime capacity " + CombatRuntimeLimits.STATUS_CAPACITY);
            }

            int modifierDefinitions = CountModifiers(data);

            if (modifierDefinitions > CombatRuntimeLimits.STAT_MODIFIER_CAPACITY)
            {
                errors.Add(
                    "Модификаторы: достижимый минимум " + modifierDefinitions
                    + " не помещается в runtime capacity " + CombatRuntimeLimits.STAT_MODIFIER_CAPACITY);
            }
        }

        private static int CountModifiers(CombatCatalogData data)
        {
            int count = 0;

            for (int index = 0; index < data.Abilities.Count; index++)
                count += CountModifiers(data.Abilities[index]?.Effects);

            for (int index = 0; index < data.Statuses.Count; index++)
                count += CountModifiers(data.Statuses[index]?.PeriodicEffects);

            for (int index = 0; index < data.Projectiles.Count; index++)
                count += CountModifiers(data.Projectiles[index]?.ImpactEffects);

            for (int index = 0; index < data.Zones.Count; index++)
                count += CountModifiers(data.Zones[index]?.Effects);

            return count;
        }

        private static int CountModifiers(IReadOnlyList<CombatEffectData> effects)
        {
            if (effects == null)
                return 0;

            int count = 0;

            for (int index = 0; index < effects.Count; index++)
            {
                if (effects[index] is ModifyStatCombatEffectData)
                    count++;
            }

            return count;
        }

        /// <summary>
        /// Проверяет ссылку на другое определение: она заполнена и это определение
        /// перечислено в каталоге.
        /// </summary>
        /// <remarks>
        /// Второй половины мало кто ждёт, но она главная. Ассет можно завести и указать
        /// на него ссылкой, забыв добавить его в списки каталога, — тогда он существует
        /// в редакторе, но не существует для сети: по номеру его не найдёт ни клиент,
        /// ни сервер, и в хэш контента он не попадёт. Снаружи это выглядит как способность,
        /// которая просто ничего не делает.
        /// </remarks>
        private static void ValidateReference(
            CombatDefinition definition,
            string kind,
            string owner,
            HashSet<ushort> knownIds,
            List<string> errors)
        {
            if (definition == null)
            {
                errors.Add(owner + ": не задана ссылка на " + kind);

                return;
            }

            if (knownIds.Contains(definition.Id) == false)
                errors.Add(owner + ": " + kind + " " + definition.Id + " не перечислен в каталоге");
        }

        private static void ValidateStatusCycles(IReadOnlyList<StatusDefinition> statuses, List<string> errors)
        {
            Dictionary<ushort, StatusDefinition> byId = new Dictionary<ushort, StatusDefinition>();

            for (int i = 0; i < statuses.Count; i++)
            {
                StatusDefinition status = statuses[i];

                if (status != null && status.Id != 0 && byId.ContainsKey(status.Id) == false)
                    byId.Add(status.Id, status);
            }

            HashSet<ushort> visited = new HashSet<ushort>();
            HashSet<ushort> visiting = new HashSet<ushort>();

            foreach (KeyValuePair<ushort, StatusDefinition> pair in byId)
                VisitStatus(pair.Key, pair.Value, byId, visited, visiting, errors);
        }

        private static void VisitStatus(
            ushort id,
            StatusDefinition status,
            Dictionary<ushort, StatusDefinition> byId,
            HashSet<ushort> visited,
            HashSet<ushort> visiting,
            List<string> errors)
        {
            if (visited.Contains(id))
                return;

            if (visiting.Add(id) == false)
            {
                errors.Add("Статусы: циклическая ссылка через " + id);

                return;
            }

            for (int i = 0; i < status.PeriodicEffects.Count; i++)
            {
                if ((status.PeriodicEffects[i] is ApplyStatusCombatEffectData applyStatus) == false)
                    continue;

                if (byId.TryGetValue(CombatDefinition.IdOf(applyStatus.Status), out StatusDefinition child))
                    VisitStatus(child.Id, child, byId, visited, visiting, errors);
            }

            visiting.Remove(id);
            visited.Add(id);
        }
    }
}
