using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Номера определений, перечисленных в каталоге: по ним проверяются ссылки между определениями.</summary>
    public sealed class CombatCatalogKnownIds
    {
        private readonly HashSet<ushort> _statuses;
        private readonly HashSet<ushort> _stats;
        private readonly HashSet<ushort> _damageTypes;
        private readonly HashSet<ushort> _projectiles;
        private readonly HashSet<ushort> _zones;
        private readonly HashSet<ushort> _effectSets;
        private readonly HashSet<ushort> _actions;

        public CombatCatalogKnownIds(
            HashSet<ushort> statuses,
            HashSet<ushort> stats,
            HashSet<ushort> damageTypes,
            HashSet<ushort> projectiles,
            HashSet<ushort> zones,
            HashSet<ushort> effectSets,
            HashSet<ushort> actions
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

        public HashSet<ushort> Statuses => _statuses;
        public HashSet<ushort> Stats => _stats;
        public HashSet<ushort> DamageTypes => _damageTypes;
        public HashSet<ushort> Projectiles => _projectiles;
        public HashSet<ushort> Zones => _zones;
        public HashSet<ushort> EffectSets => _effectSets;

        /// <summary>Боевые действия, которые не способности: на них ссылаются удары связок.</summary>
        public HashSet<ushort> Actions => _actions;
    }
}
