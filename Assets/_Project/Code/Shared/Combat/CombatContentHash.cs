using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Детерминированный отпечаток всех чисел, от которых зависит симуляция боя.</summary>
    public static class CombatContentHash
    {
        private const ulong OFFSET_BASIS = 14695981039346656037UL;
        private const ulong PRIME = 1099511628211UL;

        public static ulong Compute(CombatCatalogData data, CombatAimParams aim)
        {
            ulong hash = OFFSET_BASIS;

            AddAim(ref hash, aim);
            AddAbilities(ref hash, data.Abilities);
            AddStatuses(ref hash, data.Statuses);
            AddStats(ref hash, data.Stats);
            AddDamageTypes(ref hash, data.DamageTypes);
            AddWeapons(ref hash, data.Weapons);
            AddProjectiles(ref hash, data.Projectiles);
            AddZones(ref hash, data.Zones);
            AddDodge(ref hash, data.Dodge);
            AddHealth(ref hash, data.Health);
            AddInt(ref hash, data.InputBufferTicks);

            return hash;
        }

        /// <summary>Кладёт в хэш номер ссылки. Пустая ссылка — ноль, и это законное значение.</summary>
        /// <remarks>
        /// Ссылки на ассеты в хэш не годятся сами по себе: на сервере и на клиенте это разные
        /// объекты в памяти. Сводится именно номер — то единственное, что обе стороны видят
        /// одинаково и что потом едет по сети.
        /// </remarks>
        private static void AddDefinition(ref ulong hash, CombatDefinition definition)
        {
            AddUshort(ref hash, definition == null ? (ushort)0 : definition.Id);
        }

        private static void AddAim(ref ulong hash, CombatAimParams aim)
        {
            AddFloat(ref hash, aim.MinZoom);
            AddFloat(ref hash, aim.MaxZoom);
            AddFloat(ref hash, aim.ShoulderOffset.x);
            AddFloat(ref hash, aim.ShoulderOffset.y);
            AddFloat(ref hash, aim.ShoulderOffset.z);
            AddFloat(ref hash, aim.PivotOffset.x);
            AddFloat(ref hash, aim.PivotOffset.y);
            AddFloat(ref hash, aim.PivotOffset.z);
            AddFloat(ref hash, aim.CollisionMargin);
            AddFloat(ref hash, aim.CollisionProbeRadius);
        }

        private static void AddAbilities(ref ulong hash, IReadOnlyList<AbilityDefinition> definitions)
        {
            List<AbilityDefinition> sorted = Sorted(definitions, definition => definition.Id);
            AddInt(ref hash, sorted.Count);

            for (int i = 0; i < sorted.Count; i++)
            {
                AbilityDefinition definition = sorted[i];
                AddUshort(ref hash, definition.Id);
                AddInt(ref hash, definition.CooldownTicks);
                AddInt(ref hash, definition.MaxCharges);
                AddInt(ref hash, definition.WindupTicks);
                AddInt(ref hash, definition.ActiveTicks);
                AddInt(ref hash, definition.RecoveryTicks);
                AddTargeting(ref hash, definition.Targeting);
                AddEffects(ref hash, definition.Effects);
            }
        }

        private static void AddStatuses(ref ulong hash, IReadOnlyList<StatusDefinition> definitions)
        {
            List<StatusDefinition> sorted = Sorted(definitions, definition => definition.Id);
            AddInt(ref hash, sorted.Count);

            for (int i = 0; i < sorted.Count; i++)
            {
                StatusDefinition definition = sorted[i];
                AddUshort(ref hash, definition.Id);
                AddInt(ref hash, definition.DurationTicks);
                AddInt(ref hash, definition.PeriodTicks);
                AddInt(ref hash, definition.MaxStacks);
                AddByte(ref hash, (byte)definition.StackPolicy);
                AddByte(ref hash, (byte)definition.StackScope);
                AddBool(ref hash, definition.RemoveOnDeath);
                AddInt(ref hash, definition.MaximumSourceInstances);
                AddEffects(ref hash, definition.PeriodicEffects);
            }
        }

        private static void AddStats(ref ulong hash, IReadOnlyList<StatDefinition> definitions)
        {
            List<StatDefinition> sorted = Sorted(definitions, definition => definition.Id);
            AddInt(ref hash, sorted.Count);

            for (int i = 0; i < sorted.Count; i++)
            {
                AddUshort(ref hash, sorted[i].Id);
                AddByte(ref hash, (byte)sorted[i].Kind);
                AddFloat(ref hash, sorted[i].BaseValue);
            }
        }

        private static void AddDamageTypes(ref ulong hash, IReadOnlyList<DamageTypeDefinition> definitions)
        {
            List<DamageTypeDefinition> sorted = Sorted(definitions, definition => definition.Id);
            AddInt(ref hash, sorted.Count);

            for (int i = 0; i < sorted.Count; i++)
                AddUshort(ref hash, sorted[i].Id);
        }

        private static void AddWeapons(ref ulong hash, IReadOnlyList<WeaponDefinition> definitions)
        {
            List<WeaponDefinition> sorted = Sorted(definitions, definition => definition.Id);
            AddInt(ref hash, sorted.Count);

            for (int i = 0; i < sorted.Count; i++)
            {
                WeaponDefinition definition = sorted[i];
                AddUshort(ref hash, definition.Id);
                MeleeWeaponDefinition melee = definition as MeleeWeaponDefinition;
                AddBow(ref hash, definition as BowWeaponDefinition);
                AddInt(ref hash, melee == null ? 0 : melee.Actions.Count);

                for (int actionIndex = 0; melee != null && actionIndex < melee.Actions.Count; actionIndex++)
                {
                    CombatActionTiming action = melee.Actions[actionIndex];
                    AddInt(ref hash, action.WindupTicks);
                    AddInt(ref hash, action.ActiveTicks);
                    AddInt(ref hash, action.RecoveryTicks);
                    AddInt(ref hash, action.FinishTicks);
                    AddInt(ref hash, action.ContinueWindowTicks);
                    AddHitShape(ref hash, action.HitShape);
                    AddEffects(ref hash, action.Effects);
                }
            }
        }

        private static void AddBow(ref ulong hash, BowWeaponDefinition definition)
        {
            if (definition == null)
            {
                AddByte(ref hash, 0);

                return;
            }

            AddByte(ref hash, 1);
            AddInt(ref hash, definition.MinDrawTicks);
            AddInt(ref hash, definition.MaxDrawTicks);
            AddFloat(ref hash, definition.MovementMultiplier);
            AddFloat(ref hash, definition.MinSpeed);
            AddFloat(ref hash, definition.MaxSpeed);
            AddFloat(ref hash, definition.MinDamageMultiplier);
            AddFloat(ref hash, definition.MaxDamageMultiplier);
            AddInt(ref hash, definition.ReleaseTicks);
            AddInt(ref hash, definition.RecoveryTicks);
            AddDefinition(ref hash, definition.Projectile);
        }

        private static void AddHitShape(ref ulong hash, CombatHitShapeDefinition definition)
        {
            if (definition == null)
            {
                AddByte(ref hash, 0);

                return;
            }

            AddByte(ref hash, 1);
            AddByte(ref hash, (byte)definition.Type);
            AddFloat(ref hash, definition.LocalPosition.x);
            AddFloat(ref hash, definition.LocalPosition.y);
            AddFloat(ref hash, definition.LocalPosition.z);
            AddFloat(ref hash, definition.Radius);
            AddFloat(ref hash, definition.Height);
            AddFloat(ref hash, definition.HalfAngleDegrees);
            AddByte(ref hash, definition.ZoneIndex);
            AddFloat(ref hash, definition.DamageMultiplier);
        }

        private static void AddProjectiles(ref ulong hash, IReadOnlyList<ProjectileDefinition> definitions)
        {
            List<ProjectileDefinition> sorted = Sorted(definitions, definition => definition.Id);
            AddInt(ref hash, sorted.Count);

            for (int i = 0; i < sorted.Count; i++)
            {
                ProjectileDefinition definition = sorted[i];
                AddUshort(ref hash, definition.Id);
                AddFloat(ref hash, definition.Speed);
                AddFloat(ref hash, definition.Gravity);
                AddFloat(ref hash, definition.Radius);
                AddInt(ref hash, definition.LifetimeTicks);
                AddFloat(ref hash, definition.MaxSubstep);
                AddByte(ref hash, definition.HitsCharacters ? (byte)1 : (byte)0);
                AddEffects(ref hash, definition.ImpactEffects);
            }
        }

        private static void AddZones(ref ulong hash, IReadOnlyList<ZoneDefinition> definitions)
        {
            List<ZoneDefinition> sorted = Sorted(definitions, definition => definition.Id);
            AddInt(ref hash, sorted.Count);

            for (int i = 0; i < sorted.Count; i++)
            {
                ZoneDefinition definition = sorted[i];
                AddUshort(ref hash, definition.Id);
                AddFloat(ref hash, definition.Radius);
                AddFloat(ref hash, definition.Height);
                AddInt(ref hash, definition.LifetimeTicks);
                AddInt(ref hash, definition.PeriodTicks);
                AddByte(ref hash, definition.FiresOnSpawn ? (byte)1 : (byte)0);
                AddByte(ref hash, (byte)definition.Side);
                AddByte(ref hash, definition.AffectsOwner ? (byte)1 : (byte)0);
                AddInt(ref hash, definition.MaxTargets);
                AddEffects(ref hash, definition.Effects);
            }
        }

        private static void AddDodge(ref ulong hash, DodgeDefinition definition)
        {
            AddInt(ref hash, definition.DurationTicks);
            AddInt(ref hash, definition.IframeStartTick);
            AddInt(ref hash, definition.IframeEndTick);
            AddFloat(ref hash, definition.Speed);
            AddFloat(ref hash, definition.StaminaMax);
            AddFloat(ref hash, definition.StaminaCost);
            AddFloat(ref hash, definition.StaminaRegenPerTick);
            AddInt(ref hash, definition.StaminaRegenBlockTicks);
        }

        private static void AddHealth(ref ulong hash, HealthDefinition definition)
        {
            AddFloat(ref hash, definition.MaxHealth);
            AddFloat(ref hash, definition.RegenPerTick);
            AddInt(ref hash, definition.RegenDelayTicks);
            AddInt(ref hash, definition.RespawnTicks);
            AddInt(ref hash, definition.SpawnProtectionTicks);
        }

        private static void AddTargeting(ref ulong hash, CombatTargetingData targeting)
        {
            if (targeting is SelfCombatTargetingData)
            {
                AddByte(ref hash, 1);

                return;
            }

            if (targeting is AimPointCombatTargetingData aimPoint)
            {
                AddByte(ref hash, 2);
                AddFloat(ref hash, aimPoint.MaxDistance);

                return;
            }

            if (targeting is DirectionCombatTargetingData direction)
            {
                AddByte(ref hash, 3);
                AddFloat(ref hash, direction.Distance);

                return;
            }

            if (targeting is PointFromAimCombatTargetingData pointFromAim)
            {
                AddByte(ref hash, 4);
                AddFloat(ref hash, pointFromAim.MaxDistance);

                return;
            }

            if (targeting is RadialAroundSelfCombatTargetingData radial)
            {
                AddByte(ref hash, 5);
                AddFloat(ref hash, radial.Radius);
                AddInt(ref hash, radial.MaxTargets);
                AddByte(ref hash, (byte)radial.Side);
                AddByte(ref hash, radial.IncludesSelf ? (byte)1 : (byte)0);

                return;
            }

            if (targeting is TargetsInVolumeCombatTargetingData volume)
            {
                AddByte(ref hash, 6);
                AddHitShape(ref hash, volume.Volume);
                AddInt(ref hash, volume.MaxTargets);
                AddByte(ref hash, (byte)volume.Side);
                AddByte(ref hash, volume.IncludesSelf ? (byte)1 : (byte)0);

                return;
            }

            AddByte(ref hash, 0);
        }

        private static void AddEffects(ref ulong hash, IReadOnlyList<CombatEffectData> effects)
        {
            AddInt(ref hash, effects.Count);

            for (int i = 0; i < effects.Count; i++)
            {
                CombatEffectData effect = effects[i];

                if (effect is DamageCombatEffectData damage)
                {
                    AddByte(ref hash, 1);
                    AddFloat(ref hash, damage.Amount);
                    AddDefinition(ref hash, damage.DamageType);
                    AddByte(ref hash, damage.IsIndirect ? (byte)1 : (byte)0);
                }
                else if (effect is HealCombatEffectData heal)
                {
                    AddByte(ref hash, 2);
                    AddFloat(ref hash, heal.Amount);
                }
                else if (effect is ApplyStatusCombatEffectData applyStatus)
                {
                    AddByte(ref hash, 3);
                    AddDefinition(ref hash, applyStatus.Status);
                    AddFloat(ref hash, applyStatus.Potency);
                }
                else if (effect is ModifyStatCombatEffectData modifier)
                {
                    AddByte(ref hash, 4);
                    AddDefinition(ref hash, modifier.Stat);
                    AddFloat(ref hash, modifier.Add);
                    AddFloat(ref hash, modifier.Multiply);
                    AddInt(ref hash, modifier.DurationTicks);
                    AddBool(ref hash, modifier.RemoveOnDeath);
                }
                else if (effect is SpawnProjectileCombatEffectData projectile)
                {
                    AddByte(ref hash, 5);
                    AddDefinition(ref hash, projectile.Projectile);
                }
                else if (effect is GrantParryCombatEffectData parry)
                {
                    AddByte(ref hash, 12);
                    AddInt(ref hash, parry.DurationTicks);
                    AddInt(ref hash, parry.StaggerTicks);
                }
                else if (effect is SpawnZoneCombatEffectData zone)
                {
                    AddByte(ref hash, 11);
                    AddDefinition(ref hash, zone.Zone);
                }
                else if (effect is GrantInvulnerabilityCombatEffectData invulnerability)
                {
                    AddByte(ref hash, 10);
                    AddInt(ref hash, invulnerability.DurationTicks);
                }
                else if (effect is GrantInvisibilityCombatEffectData invisibility)
                {
                    AddByte(ref hash, 13);
                    AddInt(ref hash, invisibility.DurationTicks);
                }
                else if (effect is KnockbackCombatEffectData knockback)
                {
                    AddByte(ref hash, 6);
                    AddFloat(ref hash, knockback.Force);
                    AddByte(ref hash, (byte)knockback.Direction);
                    AddFloat(ref hash, knockback.LiftShare);
                }
                else if (effect is StaggerCombatEffectData stagger)
                {
                    AddByte(ref hash, 7);
                    AddInt(ref hash, stagger.DurationTicks);
                }
                else if (effect is LifestealCombatEffectData lifesteal)
                {
                    AddByte(ref hash, 8);
                    AddFloat(ref hash, lifesteal.Fraction);
                    AddInt(ref hash, lifesteal.DurationTicks);
                }
                else if (effect is DispelStatusCombatEffectData dispel)
                {
                    AddByte(ref hash, 10);
                    AddDefinition(ref hash, dispel.Status);
                }
                else
                {
                    AddByte(ref hash, 0);
                }
            }
        }

        private static List<T> Sorted<T>(IReadOnlyList<T> definitions, Func<T, ushort> idOf) where T : class
        {
            List<T> sorted = new List<T>(definitions.Count);

            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i] != null)
                    sorted.Add(definitions[i]);
            }

            sorted.Sort((left, right) => idOf(left).CompareTo(idOf(right)));

            return sorted;
        }

        private static void AddBool(ref ulong hash, bool value)
        {
            AddByte(ref hash, value ? (byte)1 : (byte)0);
        }

        private static void AddFloat(ref ulong hash, float value)
        {
            AddInt(ref hash, BitConverter.SingleToInt32Bits(value));
        }

        private static void AddUshort(ref ulong hash, ushort value)
        {
            AddByte(ref hash, (byte)value);
            AddByte(ref hash, (byte)(value >> 8));
        }

        private static void AddInt(ref ulong hash, int value)
        {
            unchecked
            {
                uint bits = (uint)value;
                AddByte(ref hash, (byte)bits);
                AddByte(ref hash, (byte)(bits >> 8));
                AddByte(ref hash, (byte)(bits >> 16));
                AddByte(ref hash, (byte)(bits >> 24));
            }
        }

        private static void AddByte(ref ulong hash, byte value)
        {
            hash ^= value;
            hash *= PRIME;
        }
    }
}
