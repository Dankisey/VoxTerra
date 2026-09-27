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

        public CombatCatalogKnownIds(
            HashSet<ushort> statuses,
            HashSet<ushort> stats,
            HashSet<ushort> damageTypes,
            HashSet<ushort> projectiles
        )
        {
            _statuses = statuses;
            _stats = stats;
            _damageTypes = damageTypes;
            _projectiles = projectiles;
        }

        public HashSet<ushort> Statuses => _statuses;
        public HashSet<ushort> Stats => _stats;
        public HashSet<ushort> DamageTypes => _damageTypes;
        public HashSet<ushort> Projectiles => _projectiles;
    }
}
