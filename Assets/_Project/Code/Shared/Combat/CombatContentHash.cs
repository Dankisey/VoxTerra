using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Детерминированный отпечаток всех чисел, от которых зависит симуляция боя.</summary>
    /// <remarks>
    /// На этом отпечатке стоит рукопожатие клиента с сервером: разошёлся хоть бит — клиент
    /// в бой не пускается. Сервер и клиент собираются из одного кода, поэтому правка
    /// отпечатка безопасна, пока обе стороны пересобраны; разные сборки она рассорит.
    /// Метка вида у каждого вида своя: одна метка на два вида делает их неразличимыми.
    /// </remarks>
    public static class CombatContentHash
    {
        private const byte ABSENT = 0;
        private const byte PRESENT = 1;

        private const byte UNKNOWN_TARGETING = 0;
        private const byte SELF_TARGETING = 1;
        private const byte AIM_POINT_TARGETING = 2;
        private const byte DIRECTION_TARGETING = 3;
        private const byte POINT_FROM_AIM_TARGETING = 4;
        private const byte RADIAL_AROUND_SELF_TARGETING = 5;
        private const byte TARGETS_IN_VOLUME_TARGETING = 6;
        private const byte AIMED_TARGET_TARGETING = 7;
        private const byte STRIKE_VOLUME_TARGETING = 8;
        private const byte TRACKED_PROJECTILE_TARGETING = 9;

        private const byte UNKNOWN_TRIGGER = 0;
        private const byte PHASE_DELAY_TRIGGER = 1;
        private const byte WHOLE_PHASE_TRIGGER = 2;
        private const byte EVENT_TRIGGER = 3;

        private const byte UNKNOWN_EFFECT = 0;
        private const byte DAMAGE_EFFECT = 1;
        private const byte HEAL_EFFECT = 2;
        private const byte APPLY_STATUS_EFFECT = 3;
        private const byte SPAWN_PROJECTILE_EFFECT = 5;
        private const byte KNOCKBACK_EFFECT = 6;
        private const byte STAGGER_EFFECT = 7;
        private const byte SPAWN_ZONE_EFFECT = 11;
        private const byte DISPEL_STATUS_EFFECT = 14;
        private const byte CLEANSE_EFFECT = 15;
        private const byte CHARGED_SHOT_EFFECT = 16;

        private const byte UNKNOWN_INPUT_RULE = 0;
        private const byte START_ACTION_PRESS_RULE = 1;
        private const byte CHARGE_HOLD_RULE = 2;
        private const byte CONTINUE_COMBO_HOLD_RULE = 3;
        private const byte GO_TO_PHASE_RELEASE_RULE = 4;
        private const byte CANCEL_BELOW_CHARGE_RELEASE_RULE = 5;

        private const byte UNKNOWN_LASTING_EFFECT = 0;
        private const byte MODIFY_STAT_LASTING_EFFECT = 1;
        private const byte INVULNERABILITY_LASTING_EFFECT = 2;
        private const byte INVISIBILITY_LASTING_EFFECT = 3;
        private const byte PARRY_WINDOW_LASTING_EFFECT = 4;
        private const byte LIFESTEAL_LASTING_EFFECT = 5;

        public static ulong Compute(CombatCatalogData data, CombatAimParams aim)
        {
            CombatContentHashWriter writer = new CombatContentHashWriter();

            AddAim(writer, aim);
            AddAbilities(writer, data.Abilities);
            AddActions(writer, data.Actions);
            AddStatuses(writer, data.Statuses);
            AddStats(writer, data.Stats);
            AddDamageTypes(writer, data.DamageTypes);
            AddWeapons(writer, data.Weapons);
            AddProjectiles(writer, data.Projectiles);
            AddZones(writer, data.Zones);
            AddEffectSets(writer, data.EffectSets);
            AddDodge(writer, data.Dodge);
            AddHealth(writer, data.Health);
            writer.AddInt(data.InputBufferTicks);

            return writer.Hash;
        }

        private static void AddAim(CombatContentHashWriter writer, CombatAimParams aim)
        {
            writer.AddFloat(aim.MinZoom);
            writer.AddFloat(aim.MaxZoom);
            writer.AddFloat(aim.ShoulderOffset.x);
            writer.AddFloat(aim.ShoulderOffset.y);
            writer.AddFloat(aim.ShoulderOffset.z);
            writer.AddFloat(aim.PivotOffset.x);
            writer.AddFloat(aim.PivotOffset.y);
            writer.AddFloat(aim.PivotOffset.z);
            writer.AddFloat(aim.CollisionMargin);
            writer.AddFloat(aim.CollisionProbeRadius);
        }

        private static void AddAbilities(CombatContentHashWriter writer, IReadOnlyList<AbilityDefinition> definitions)
        {
            List<AbilityDefinition> abilities = SortedById(definitions);
            writer.AddInt(abilities.Count);

            foreach (AbilityDefinition ability in abilities)
            {
                writer.AddUshort(ability.Id);
                writer.AddInt(ability.CooldownTicks);
                writer.AddInt(ability.MaxCharges);
                AddActionBody(writer, ability);
            }
        }

        private static void AddActions(CombatContentHashWriter writer, IReadOnlyList<CombatActionDefinition> definitions)
        {
            List<CombatActionDefinition> actions = SortedById(definitions);
            writer.AddInt(actions.Count);

            foreach (CombatActionDefinition action in actions)
            {
                writer.AddUshort(action.Id);
                AddActionBody(writer, action);
            }
        }

        /// <summary>Фазы, правила ввода и инструкции — общая часть удара оружия, выстрела и способности.</summary>
        private static void AddActionBody(CombatContentHashWriter writer, CombatActionDefinition action)
        {
            writer.AddInt(action.WindupTicks);
            writer.AddInt(action.ActiveTicks);
            writer.AddInt(action.RecoveryTicks);
            writer.AddInt(action.FinishTicks);
            writer.AddBool(action.IsUsableInWater);
            AddPressRules(writer, action.PressRules);
            AddHoldRules(writer, action.HoldRules);
            AddReleaseRules(writer, action.ReleaseRules);
            writer.AddInt(action.Instructions.Count);

            foreach (ActionInstructionData instruction in action.Instructions)
                AddInstruction(writer, instruction);
        }

        /// <remarks>Метки правил ввода — одно пространство на все три списка: так их не спутать между списками.</remarks>
        private static void AddPressRules(CombatContentHashWriter writer, IReadOnlyList<ActionPressRuleData> rules)
        {
            writer.AddInt(rules.Count);

            foreach (ActionPressRuleData rule in rules)
                writer.AddByte(rule is StartActionPressRuleData ? START_ACTION_PRESS_RULE : UNKNOWN_INPUT_RULE);
        }

        private static void AddHoldRules(CombatContentHashWriter writer, IReadOnlyList<ActionHoldRuleData> rules)
        {
            writer.AddInt(rules.Count);

            foreach (ActionHoldRuleData rule in rules)
            {
                switch (rule)
                {
                    case ChargeHoldRuleData charge:
                        writer.AddByte(CHARGE_HOLD_RULE);
                        writer.AddInt(charge.MinChargeTicks);
                        writer.AddInt(charge.MaxChargeTicks);
                        writer.AddFloat(charge.MovementMultiplier);
                        break;

                    case ContinueComboHoldRuleData _:
                        writer.AddByte(CONTINUE_COMBO_HOLD_RULE);
                        break;

                    default:
                        writer.AddByte(UNKNOWN_INPUT_RULE);
                        break;
                }
            }
        }

        private static void AddReleaseRules(CombatContentHashWriter writer, IReadOnlyList<ActionReleaseRuleData> rules)
        {
            writer.AddInt(rules.Count);

            foreach (ActionReleaseRuleData rule in rules)
            {
                switch (rule)
                {
                    case GoToPhaseReleaseRuleData goToPhase:
                        writer.AddByte(GO_TO_PHASE_RELEASE_RULE);
                        writer.AddByte((byte)goToPhase.Phase);
                        break;

                    case CancelBelowChargeReleaseRuleData cancel:
                        writer.AddByte(CANCEL_BELOW_CHARGE_RELEASE_RULE);
                        writer.AddInt(cancel.MinChargeTicks);
                        break;

                    default:
                        writer.AddByte(UNKNOWN_INPUT_RULE);
                        break;
                }
            }
        }

        private static void AddInstruction(CombatContentHashWriter writer, ActionInstructionData instruction)
        {
            if (instruction == null)
            {
                writer.AddByte(ABSENT);

                return;
            }

            writer.AddByte(PRESENT);
            AddTrigger(writer, instruction.Trigger);
            AddTargeting(writer, instruction.Targeting);
            AddEffects(writer, instruction.Effects);
        }

        private static void AddTrigger(CombatContentHashWriter writer, ActionTriggerData trigger)
        {
            switch (trigger)
            {
                case PhaseDelayActionTriggerData atDelay:
                    writer.AddByte(PHASE_DELAY_TRIGGER);
                    writer.AddByte((byte)atDelay.Phase);
                    writer.AddInt(atDelay.DelayTicks);
                    break;

                case WholePhaseActionTriggerData wholePhase:
                    writer.AddByte(WHOLE_PHASE_TRIGGER);
                    writer.AddByte((byte)wholePhase.Phase);
                    break;

                case EventActionTriggerData onEvent:
                    writer.AddByte(EVENT_TRIGGER);
                    writer.AddByte((byte)onEvent.Event);
                    break;

                default:
                    writer.AddByte(UNKNOWN_TRIGGER);
                    break;
            }
        }

        private static void AddStatuses(CombatContentHashWriter writer, IReadOnlyList<StatusDefinition> definitions)
        {
            List<StatusDefinition> statuses = SortedById(definitions);
            writer.AddInt(statuses.Count);

            foreach (StatusDefinition status in statuses)
            {
                writer.AddUshort(status.Id);
                writer.AddInt(status.DurationTicks);
                writer.AddInt(status.PeriodTicks);
                writer.AddInt(status.MaxStacks);
                writer.AddByte((byte)status.StackPolicy);
                writer.AddByte((byte)status.StackScope);
                writer.AddBool(status.RemoveOnDeath);
                writer.AddInt(status.MaximumSourceInstances);
                AddEffects(writer, status.PeriodicEffects);
                AddLastingEffects(writer, status.LastingEffects);
            }
        }

        private static void AddStats(CombatContentHashWriter writer, IReadOnlyList<StatDefinition> definitions)
        {
            List<StatDefinition> stats = SortedById(definitions);
            writer.AddInt(stats.Count);

            foreach (StatDefinition stat in stats)
            {
                writer.AddUshort(stat.Id);
                writer.AddByte((byte)stat.Kind);
                writer.AddFloat(stat.BaseValue);
            }
        }

        private static void AddDamageTypes(CombatContentHashWriter writer, IReadOnlyList<DamageTypeDefinition> definitions)
        {
            List<DamageTypeDefinition> damageTypes = SortedById(definitions);
            writer.AddInt(damageTypes.Count);

            foreach (DamageTypeDefinition damageType in damageTypes)
                writer.AddUshort(damageType.Id);
        }

        /// <remarks>
        /// У каждого оружия лежат обе части — лук и связка ударов, — и у чужого вида каждая
        /// пишется пустой: метка отсутствия лука и ноль ударов. Числа самих ударов и выстрела лежат
        /// в их боевых действиях и пишутся списком действий; оружие добавляет только ссылки и окна.
        /// </remarks>
        private static void AddWeapons(CombatContentHashWriter writer, IReadOnlyList<WeaponDefinition> definitions)
        {
            List<WeaponDefinition> weapons = SortedById(definitions);
            writer.AddInt(weapons.Count);

            foreach (WeaponDefinition weapon in weapons)
            {
                writer.AddUshort(weapon.Id);
                AddBow(writer, weapon as BowWeaponDefinition);
                AddMeleeStrikes(writer, weapon as MeleeWeaponDefinition);
            }
        }

        private static void AddBow(CombatContentHashWriter writer, BowWeaponDefinition bow)
        {
            if (bow == null)
            {
                writer.AddByte(ABSENT);

                return;
            }

            writer.AddByte(PRESENT);
            writer.AddDefinition(bow.Shot);
        }

        private static void AddMeleeStrikes(CombatContentHashWriter writer, MeleeWeaponDefinition melee)
        {
            if (melee == null)
            {
                writer.AddInt(0);

                return;
            }

            writer.AddInt(melee.Strikes.Count);

            foreach (ComboStrike strike in melee.Strikes)
            {
                if (strike == null)
                {
                    writer.AddByte(ABSENT);

                    continue;
                }

                writer.AddByte(PRESENT);
                writer.AddDefinition(strike.Action);
                writer.AddInt(strike.ContinueWindowTicks);
            }
        }

        private static void AddHitShape(CombatContentHashWriter writer, CombatHitShapeDefinition shape)
        {
            if (shape == null)
            {
                writer.AddByte(ABSENT);

                return;
            }

            writer.AddByte(PRESENT);
            writer.AddByte((byte)shape.Type);
            writer.AddFloat(shape.LocalPosition.x);
            writer.AddFloat(shape.LocalPosition.y);
            writer.AddFloat(shape.LocalPosition.z);
            writer.AddFloat(shape.Radius);
            writer.AddFloat(shape.Height);
            writer.AddFloat(shape.HalfAngleDegrees);
            writer.AddByte(shape.ZoneIndex);
            writer.AddFloat(shape.DamageMultiplier);
        }

        private static void AddProjectiles(CombatContentHashWriter writer, IReadOnlyList<ProjectileDefinition> definitions)
        {
            List<ProjectileDefinition> projectiles = SortedById(definitions);
            writer.AddInt(projectiles.Count);

            foreach (ProjectileDefinition projectile in projectiles)
            {
                writer.AddUshort(projectile.Id);
                writer.AddFloat(projectile.Speed);
                writer.AddFloat(projectile.Gravity);
                writer.AddFloat(projectile.StraightDistance);
                writer.AddFloat(projectile.Radius);
                writer.AddInt(projectile.LifetimeTicks);
                writer.AddInt(projectile.RestTicks);
                writer.AddInt(projectile.MaxRestingOnBody);
                writer.AddFloat(projectile.ParrySpeedShare);
                writer.AddFloat(projectile.UpdraftAcceleration);
                writer.AddFloat(projectile.UpdraftRiseSpeed);
                writer.AddFloat(projectile.MaxSubstep);
                writer.AddFloat(projectile.LaunchOffset.x);
                writer.AddFloat(projectile.LaunchOffset.y);
                writer.AddFloat(projectile.LaunchOffset.z);
                writer.AddBool(projectile.HitsCharacters);
                writer.AddFloat(projectile.WaterSpeedKeptPerTick);
                AddEffects(writer, projectile.ImpactEffects);
            }
        }

        private static void AddZones(CombatContentHashWriter writer, IReadOnlyList<ZoneDefinition> definitions)
        {
            List<ZoneDefinition> zones = SortedById(definitions);
            writer.AddInt(zones.Count);

            foreach (ZoneDefinition zone in zones)
            {
                writer.AddUshort(zone.Id);
                writer.AddFloat(zone.Radius);
                writer.AddFloat(zone.Height);
                writer.AddInt(zone.LifetimeTicks);
                writer.AddInt(zone.PeriodTicks);
                writer.AddBool(zone.FiresOnSpawn);
                writer.AddByte((byte)zone.Side);
                writer.AddBool(zone.AffectsOwner);
                writer.AddInt(zone.MaxTargets);
                AddEffects(writer, zone.EnterEffects);
                AddEffects(writer, zone.StayEffects);
            }
        }

        private static void AddEffectSets(CombatContentHashWriter writer, IReadOnlyList<EffectSetDefinition> definitions)
        {
            List<EffectSetDefinition> effectSets = SortedById(definitions);
            writer.AddInt(effectSets.Count);

            foreach (EffectSetDefinition effectSet in effectSets)
            {
                writer.AddUshort(effectSet.Id);
                AddEffects(writer, effectSet.Effects);
            }
        }

        private static void AddDodge(CombatContentHashWriter writer, DodgeDefinition dodge)
        {
            writer.AddInt(dodge.DurationTicks);
            writer.AddInt(dodge.IframeStartTick);
            writer.AddDefinition(dodge.IframeStatus);
            writer.AddFloat(dodge.Speed);
            writer.AddFloat(dodge.StaminaMax);
            writer.AddFloat(dodge.StaminaCost);
            writer.AddFloat(dodge.StaminaRegenPerTick);
            writer.AddInt(dodge.StaminaRegenBlockTicks);
        }

        private static void AddHealth(CombatContentHashWriter writer, HealthDefinition health)
        {
            writer.AddFloat(health.MaxHealth);
            writer.AddFloat(health.RegenPerTick);
            writer.AddInt(health.RegenDelayTicks);
            writer.AddInt(health.RespawnTicks);
            writer.AddDefinition(health.SpawnProtectionStatus);
        }

        private static void AddTargeting(CombatContentHashWriter writer, CombatTargetingData targeting)
        {
            switch (targeting)
            {
                case SelfCombatTargetingData _:
                    writer.AddByte(SELF_TARGETING);
                    break;

                case TrackedProjectileCombatTargetingData tracked:
                    writer.AddByte(TRACKED_PROJECTILE_TARGETING);
                    writer.AddDefinition(tracked.Projectile);
                    writer.AddFloat(tracked.LeadShare);
                    writer.AddInt(tracked.MaxLeadTicks);
                    writer.AddFloat(tracked.HeadAimChance);
                    writer.AddFloat(tracked.AimOffsetShare);
                    break;

                case AimPointCombatTargetingData aimPoint:
                    writer.AddByte(AIM_POINT_TARGETING);
                    writer.AddFloat(aimPoint.MaxDistance);
                    break;

                case DirectionCombatTargetingData direction:
                    writer.AddByte(DIRECTION_TARGETING);
                    writer.AddFloat(direction.Distance);
                    break;

                case PointFromAimCombatTargetingData pointFromAim:
                    writer.AddByte(POINT_FROM_AIM_TARGETING);
                    writer.AddFloat(pointFromAim.MaxDistance);
                    break;

                case RadialAroundSelfCombatTargetingData radial:
                    writer.AddByte(RADIAL_AROUND_SELF_TARGETING);
                    writer.AddFloat(radial.Radius);
                    writer.AddInt(radial.MaxTargets);
                    writer.AddByte((byte)radial.Side);
                    writer.AddBool(radial.IncludesSelf);
                    break;

                case TargetsInVolumeCombatTargetingData volume:
                    writer.AddByte(TARGETS_IN_VOLUME_TARGETING);
                    AddHitShape(writer, volume.Volume);
                    writer.AddInt(volume.MaxTargets);
                    writer.AddByte((byte)volume.Side);
                    writer.AddBool(volume.IncludesSelf);
                    break;

                case StrikeVolumeCombatTargetingData strike:
                    writer.AddByte(STRIKE_VOLUME_TARGETING);
                    AddHitShape(writer, strike.Volume);
                    break;

                case AimedTargetCombatTargetingData aimedTarget:
                    writer.AddByte(AIMED_TARGET_TARGETING);
                    writer.AddFloat(aimedTarget.MaxDistance);
                    writer.AddByte((byte)aimedTarget.Side);
                    break;

                default:
                    writer.AddByte(UNKNOWN_TARGETING);
                    break;
            }
        }

        private static void AddEffects(CombatContentHashWriter writer, IReadOnlyList<CombatEffectData> effects)
        {
            writer.AddInt(effects.Count);

            foreach (CombatEffectData effect in effects)
                AddEffect(writer, effect);
        }

        /// <remarks>
        /// У очистки чисел нет, но метка своя обязательна: без неё она неотличима от потерянного
        /// эффекта, и каталог, где очистку заменили пустой ссылкой, давал бы тот же отпечаток.
        /// </remarks>
        private static void AddEffect(CombatContentHashWriter writer, CombatEffectData effect)
        {
            switch (effect)
            {
                case DamageCombatEffectData damage:
                    writer.AddByte(DAMAGE_EFFECT);
                    writer.AddFloat(damage.Amount);
                    writer.AddDefinition(damage.DamageType);
                    writer.AddBool(damage.IsIndirect);
                    break;

                case HealCombatEffectData heal:
                    writer.AddByte(HEAL_EFFECT);
                    writer.AddFloat(heal.Amount);
                    break;

                case ApplyStatusCombatEffectData applyStatus:
                    writer.AddByte(APPLY_STATUS_EFFECT);
                    writer.AddDefinition(applyStatus.Status);
                    writer.AddFloat(applyStatus.Potency);
                    break;

                case SpawnProjectileCombatEffectData spawnProjectile:
                    writer.AddByte(SPAWN_PROJECTILE_EFFECT);
                    writer.AddDefinition(spawnProjectile.Projectile);
                    break;

                case SpawnZoneCombatEffectData spawnZone:
                    writer.AddByte(SPAWN_ZONE_EFFECT);
                    writer.AddDefinition(spawnZone.Zone);
                    break;

                case KnockbackCombatEffectData knockback:
                    writer.AddByte(KNOCKBACK_EFFECT);
                    writer.AddFloat(knockback.Force);
                    writer.AddByte((byte)knockback.Direction);
                    writer.AddFloat(knockback.LiftShare);
                    break;

                case StaggerCombatEffectData stagger:
                    writer.AddByte(STAGGER_EFFECT);
                    writer.AddInt(stagger.DurationTicks);
                    break;

                case DispelStatusCombatEffectData dispel:
                    writer.AddByte(DISPEL_STATUS_EFFECT);
                    writer.AddDefinition(dispel.Status);
                    break;

                case CleanseCombatEffectData _:
                    writer.AddByte(CLEANSE_EFFECT);
                    break;

                case ChargedShotCombatEffectData chargedShot:
                    writer.AddByte(CHARGED_SHOT_EFFECT);
                    writer.AddDefinition(chargedShot.Projectile);
                    writer.AddFloat(chargedShot.MinSpeed);
                    writer.AddFloat(chargedShot.MaxSpeed);
                    writer.AddFloat(chargedShot.MinDamageMultiplier);
                    writer.AddFloat(chargedShot.MaxDamageMultiplier);
                    break;

                default:
                    writer.AddByte(UNKNOWN_EFFECT);
                    break;
            }
        }

        private static void AddLastingEffects(CombatContentHashWriter writer, IReadOnlyList<LastingEffectData> effects)
        {
            writer.AddInt(effects.Count);

            foreach (LastingEffectData effect in effects)
                AddLastingEffect(writer, effect);
        }

        /// <remarks>Метки длящихся эффектов — своё пространство: список отделён от мгновенных счётчиком.</remarks>
        private static void AddLastingEffect(CombatContentHashWriter writer, LastingEffectData effect)
        {
            switch (effect)
            {
                case ModifyStatLastingEffectData modifier:
                    writer.AddByte(MODIFY_STAT_LASTING_EFFECT);
                    writer.AddDefinition(modifier.Stat);
                    writer.AddFloat(modifier.Add);
                    writer.AddFloat(modifier.Multiply);
                    writer.AddByte((byte)modifier.StackPolicy);
                    break;

                case InvulnerabilityLastingEffectData invulnerability:
                    writer.AddByte(INVULNERABILITY_LASTING_EFFECT);
                    writer.AddBool(invulnerability.IsBrokenByAttacking);
                    break;

                case InvisibilityLastingEffectData _:
                    writer.AddByte(INVISIBILITY_LASTING_EFFECT);
                    break;

                case ParryWindowLastingEffectData parryWindow:
                    writer.AddByte(PARRY_WINDOW_LASTING_EFFECT);
                    writer.AddDefinition(parryWindow.Reply);
                    break;

                case LifestealLastingEffectData lifesteal:
                    writer.AddByte(LIFESTEAL_LASTING_EFFECT);
                    writer.AddFloat(lifesteal.Fraction);
                    break;

                default:
                    writer.AddByte(UNKNOWN_LASTING_EFFECT);
                    break;
            }
        }

        /// <summary>Непустые определения по возрастанию номера: порядок в списке каталога на отпечаток не влияет.</summary>
        /// <remarks>
        /// Пустота проверяется по ссылке, а не оператором Unity: так было всегда, и уничтоженный
        /// ассет, который Unity считает равным null, в отпечаток по-прежнему попадает.
        /// </remarks>
        private static List<T> SortedById<T>(IReadOnlyList<T> definitions) where T : CombatDefinition
        {
            List<T> sorted = new List<T>(definitions.Count);

            foreach (T definition in definitions)
            {
                bool isReferenceSet = ReferenceEquals(definition, null) == false;

                if (isReferenceSet)
                    sorted.Add(definition);
            }

            sorted.Sort((left, right) => left.Id.CompareTo(right.Id));

            return sorted;
        }
    }
}
