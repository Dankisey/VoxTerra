using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using UnityEditor;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Находит сохранённые определения, включая не включённые в каталог черновики.</summary>
    public sealed class CombatDefinitionAssets
    {
        private readonly string _root;

        public CombatDefinitionAssets(string root)
        {
            _root = root;
        }

        public IReadOnlyList<CombatDefinition> ReadAll()
        {
            List<CombatDefinition> definitions = new List<CombatDefinition>();
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(CombatDefinition), new[] { _root });
            Array.Sort(guids, StringComparer.Ordinal);

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                CombatDefinition definition = AssetDatabase.LoadAssetAtPath<CombatDefinition>(path);

                if (definition != null)
                    definitions.Add(definition);
            }

            return definitions;
        }

        /// <remarks>Статическое соответствие типов не зависит от каталога и используется редакторскими проверками.</remarks>
        public static CombatIdSpace SpaceOf(CombatDefinition definition)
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
                _ => throw new ArgumentException("Unknown combat definition type.", nameof(definition))
            };
        }
    }
}
