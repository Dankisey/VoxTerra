using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;

namespace _Project.Code.Shared.Combat.Content
{
    public sealed class CombatContentHash
    {
        private const byte ABSENT = 0;
        private const byte PRESENT = 1;

        private const byte UNKNOWN_TARGETING = 0;

        private const byte UNKNOWN_TRIGGER = 0;

        private const byte UNKNOWN_EFFECT = 0;

        private const byte UNKNOWN_INPUT_RULE = 0;

        private const byte UNKNOWN_LASTING_EFFECT = 0;
        private readonly LastingEffectModules _lastingEffects;
        private readonly ActionInputRuleModules _actionInputRuleModules;
        private readonly ActionTriggerModules _actionTriggerModules;
        private readonly CombatEffectModules _combatEffectModules;
        private readonly CombatTargetingModules _combatTargetingModules;

        public CombatContentHash(
            LastingEffectModules lastingEffects,
            ActionInputRuleModules actionInputRuleModulesDependency,
            ActionTriggerModules actionTriggerModulesDependency,
            CombatEffectModules combatEffectModulesDependency,
            CombatTargetingModules combatTargetingModulesDependency
        )
        {
            _actionInputRuleModules = actionInputRuleModulesDependency;
            _actionTriggerModules = actionTriggerModulesDependency;
            _combatEffectModules = combatEffectModulesDependency;
            _combatTargetingModules = combatTargetingModulesDependency;
            _lastingEffects = lastingEffects;
        }

        public ulong Compute(CombatCatalogData data, CombatAimParams aim)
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

        internal void AddTrigger(CombatContentHashWriter writer, ActionTriggerData trigger)
        {
            ActionTriggerModule module = null;
            bool hasModule = trigger != null && _actionTriggerModules.TryGet(trigger.GetType(), out module);

            if (hasModule == false)
            {
                writer.AddByte(UNKNOWN_TRIGGER);

                return;
            }

            writer.AddByte(module.HashTag);
            module.WriteFields(writer, trigger);
        }

        internal void AddLastingEffect(CombatContentHashWriter writer, LastingEffectData effect)
        {
            LastingEffectModule module = null;
            bool hasModule = effect != null && _lastingEffects.TryGet(effect.GetType(), out module);

            if (hasModule == false)
            {
                writer.AddByte(UNKNOWN_LASTING_EFFECT);

                return;
            }

            writer.AddByte(module.HashTag);
            module.WriteFields(writer, effect);
        }

        internal void AddPressRules(CombatContentHashWriter writer, IReadOnlyList<ActionPressRuleData> rules)
        {
            writer.AddInt(rules.Count);

            foreach (ActionPressRuleData rule in rules)
            {
                ActionPressRuleModule module = null;
                bool hasModule = rule != null && _actionInputRuleModules.TryGetPress(rule.GetType(), out module);

                if (hasModule == false)
                {
                    writer.AddByte(UNKNOWN_INPUT_RULE);

                    continue;
                }

                writer.AddByte(module.HashTag);
                module.WriteFields(writer, rule);
            }
        }

        internal void AddHoldRules(CombatContentHashWriter writer, IReadOnlyList<ActionHoldRuleData> rules)
        {
            writer.AddInt(rules.Count);

            foreach (ActionHoldRuleData rule in rules)
            {
                ActionHoldRuleModule module = null;
                bool hasModule = rule != null && _actionInputRuleModules.TryGetHold(rule.GetType(), out module);

                if (hasModule == false)
                {
                    writer.AddByte(UNKNOWN_INPUT_RULE);

                    continue;
                }

                writer.AddByte(module.HashTag);
                module.WriteFields(writer, rule);
            }
        }

        internal void AddReleaseRules(CombatContentHashWriter writer, IReadOnlyList<ActionReleaseRuleData> rules)
        {
            writer.AddInt(rules.Count);

            foreach (ActionReleaseRuleData rule in rules)
            {
                ActionReleaseRuleModule module = null;
                bool hasModule = rule != null && _actionInputRuleModules.TryGetRelease(rule.GetType(), out module);

                if (hasModule == false)
                {
                    writer.AddByte(UNKNOWN_INPUT_RULE);

                    continue;
                }

                writer.AddByte(module.HashTag);
                module.WriteFields(writer, rule);
            }
        }

        private void AddAim(CombatContentHashWriter writer, CombatAimParams aim)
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

        private void AddAbilities(CombatContentHashWriter writer, IReadOnlyList<AbilityDefinition> definitions)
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

        private void AddActions(CombatContentHashWriter writer, IReadOnlyList<CombatActionDefinition> definitions)
        {
            List<CombatActionDefinition> actions = SortedById(definitions);
            writer.AddInt(actions.Count);

            foreach (CombatActionDefinition action in actions)
            {
                writer.AddUshort(action.Id);
                AddActionBody(writer, action);
            }
        }

        private void AddActionBody(CombatContentHashWriter writer, CombatActionDefinition action)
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

        private void AddInstruction(CombatContentHashWriter writer, ActionInstructionData instruction)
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

        private void AddStatuses(CombatContentHashWriter writer, IReadOnlyList<StatusDefinition> definitions)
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

        private void AddStats(CombatContentHashWriter writer, IReadOnlyList<StatDefinition> definitions)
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

        private void AddDamageTypes(CombatContentHashWriter writer, IReadOnlyList<DamageTypeDefinition> definitions)
        {
            List<DamageTypeDefinition> damageTypes = SortedById(definitions);
            writer.AddInt(damageTypes.Count);

            foreach (DamageTypeDefinition damageType in damageTypes)
                writer.AddUshort(damageType.Id);
        }

        private void AddWeapons(CombatContentHashWriter writer, IReadOnlyList<WeaponDefinition> definitions)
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

        private void AddBow(CombatContentHashWriter writer, BowWeaponDefinition bow)
        {
            if (bow == null)
            {
                writer.AddByte(ABSENT);

                return;
            }

            writer.AddByte(PRESENT);
            writer.AddDefinition(bow.Shot);
        }

        private void AddMeleeStrikes(CombatContentHashWriter writer, MeleeWeaponDefinition melee)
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

        private void AddProjectiles(CombatContentHashWriter writer, IReadOnlyList<ProjectileDefinition> definitions)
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

        private void AddZones(CombatContentHashWriter writer, IReadOnlyList<ZoneDefinition> definitions)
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

        private void AddEffectSets(CombatContentHashWriter writer, IReadOnlyList<EffectSetDefinition> definitions)
        {
            List<EffectSetDefinition> effectSets = SortedById(definitions);
            writer.AddInt(effectSets.Count);

            foreach (EffectSetDefinition effectSet in effectSets)
            {
                writer.AddUshort(effectSet.Id);
                AddEffects(writer, effectSet.Effects);
            }
        }

        private void AddDodge(CombatContentHashWriter writer, DodgeDefinition dodge)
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

        private void AddHealth(CombatContentHashWriter writer, HealthDefinition health)
        {
            writer.AddFloat(health.MaxHealth);
            writer.AddFloat(health.RegenPerTick);
            writer.AddInt(health.RegenDelayTicks);
            writer.AddInt(health.RespawnTicks);
            writer.AddDefinition(health.SpawnProtectionStatus);
        }

        private void AddTargeting(CombatContentHashWriter writer, CombatTargetingData targeting)
        {
            CombatTargetingModule module = null;
            bool hasModule = targeting != null && _combatTargetingModules.TryGet(targeting.GetType(), out module);

            if (hasModule == false)
            {
                writer.AddByte(UNKNOWN_TARGETING);

                return;
            }

            writer.AddByte(module.HashTag);
            module.WriteFields(writer, targeting);
        }

        private void AddEffects(CombatContentHashWriter writer, IReadOnlyList<CombatEffectData> effects)
        {
            writer.AddInt(effects.Count);

            foreach (CombatEffectData effect in effects)
                AddEffect(writer, effect);
        }

        private void AddEffect(CombatContentHashWriter writer, CombatEffectData effect)
        {
            CombatEffectModule module = null;
            bool hasModule = effect != null
                && _combatEffectModules.TryGet(effect.GetType(), out module);

            if (hasModule == false)
            {
                writer.AddByte(UNKNOWN_EFFECT);

                return;
            }

            writer.AddByte(module.HashTag);
            module.WriteFields(writer, effect);
        }

        private void AddLastingEffects(CombatContentHashWriter writer, IReadOnlyList<LastingEffectData> effects)
        {
            writer.AddInt(effects.Count);

            foreach (LastingEffectData effect in effects)
                AddLastingEffect(writer, effect);
        }

        private List<T> SortedById<T>(IReadOnlyList<T> definitions) where T : CombatDefinition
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
