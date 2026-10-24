using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using UnityEditor;

namespace _Project.Code.Editor.Combat
{
    public sealed class CombatIdSpaceReader
    {
        public CombatIdSpace SpaceOf(CombatDefinition definition)
        {
            return definition switch
            {
                CombatActionDefinition => CombatIdSpace.Action,
                StatusDefinition => CombatIdSpace.Status,
                StatDefinition => CombatIdSpace.Stat,
                DamageTypeDefinition => CombatIdSpace.DamageType,
                WeaponDefinition => CombatIdSpace.Weapon,
                ProjectileDefinition => CombatIdSpace.Projectile,
                ZoneDefinition => CombatIdSpace.Zone,
                EffectSetDefinition => CombatIdSpace.EffectSet,
                _ => throw new ArgumentException("Unknown combat definition type.", nameof(definition))};
        }
    }
}
