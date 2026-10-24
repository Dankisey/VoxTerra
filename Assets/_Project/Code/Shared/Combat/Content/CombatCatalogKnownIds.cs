using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.Content
{
    public sealed class CombatCatalogKnownIds
    {
        private readonly Dictionary<ushort, CombatDefinition> _statuses;
        private readonly Dictionary<ushort, CombatDefinition> _stats;
        private readonly Dictionary<ushort, CombatDefinition> _damageTypes;
        private readonly Dictionary<ushort, CombatDefinition> _projectiles;
        private readonly Dictionary<ushort, CombatDefinition> _zones;
        private readonly Dictionary<ushort, CombatDefinition> _effectSets;
        private readonly Dictionary<ushort, CombatDefinition> _actions;

        public CombatCatalogKnownIds(
            Dictionary<ushort, CombatDefinition> statuses,
            Dictionary<ushort, CombatDefinition> stats,
            Dictionary<ushort, CombatDefinition> damageTypes,
            Dictionary<ushort, CombatDefinition> projectiles,
            Dictionary<ushort, CombatDefinition> zones,
            Dictionary<ushort, CombatDefinition> effectSets,
            Dictionary<ushort, CombatDefinition> actions
        )
        {
            _statuses = statuses;
            _stats = stats;
            _damageTypes = damageTypes;
            _projectiles = projectiles;
            _zones = zones;
            _effectSets = effectSets;
            _actions = actions;
        }

        public Dictionary<ushort, CombatDefinition> Statuses => _statuses;
        public Dictionary<ushort, CombatDefinition> Stats => _stats;
        public Dictionary<ushort, CombatDefinition> DamageTypes => _damageTypes;
        public Dictionary<ushort, CombatDefinition> Projectiles => _projectiles;
        public Dictionary<ushort, CombatDefinition> Zones => _zones;
        public Dictionary<ushort, CombatDefinition> EffectSets => _effectSets;

        public Dictionary<ushort, CombatDefinition> Actions => _actions;
    }
}
