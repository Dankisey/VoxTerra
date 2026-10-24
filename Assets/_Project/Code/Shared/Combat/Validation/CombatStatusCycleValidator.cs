using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;

namespace _Project.Code.Shared.Combat.Validation
{
    public static class CombatStatusCycleValidator
    {
        public static void Validate(IReadOnlyList<StatusDefinition> statuses, List<string> errors)
        {
            Dictionary<ushort, StatusDefinition> statusesById = IndexById(statuses);
            HashSet<ushort> visited = new HashSet<ushort>();
            HashSet<ushort> visiting = new HashSet<ushort>();

            foreach (KeyValuePair<ushort, StatusDefinition> pair in statusesById)
                Visit(pair.Key, pair.Value, statusesById, visited, visiting, errors);
        }

        private static Dictionary<ushort, StatusDefinition> IndexById(IReadOnlyList<StatusDefinition> statuses)
        {
            Dictionary<ushort, StatusDefinition> statusesById = new Dictionary<ushort, StatusDefinition>();

            foreach (StatusDefinition status in statuses)
            {
                bool isIndexable = status != null && status.Id != 0 && statusesById.ContainsKey(status.Id) == false;

                if (isIndexable)
                    statusesById.Add(status.Id, status);
            }

            return statusesById;
        }

        private static void Visit(
            ushort id,
            StatusDefinition status,
            Dictionary<ushort, StatusDefinition> statusesById,
            HashSet<ushort> visited,
            HashSet<ushort> visiting,
            List<string> errors
        )
        {
            if (visited.Contains(id))
                return;

            if (visiting.Add(id) == false)
            {
                errors.Add("Statuses: cyclic reference through " + id);

                return;
            }

            foreach (CombatEffectData effect in status.PeriodicEffects)
            {
                if ((effect is ApplyStatusCombatEffectData applyStatus) == false)
                    continue;

                ushort childId = CombatDefinition.IdOf(applyStatus.Status);

                if (statusesById.TryGetValue(childId, out StatusDefinition child))
                    Visit(child.Id, child, statusesById, visited, visiting, errors);
            }

            visiting.Remove(id);
            visited.Add(id);
        }
    }
}
