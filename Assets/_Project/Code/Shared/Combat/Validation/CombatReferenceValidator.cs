using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.Validation
{
    public sealed class CombatReferenceValidator
    {
        public void ValidateReference(
            CombatDefinition definition,
            string kind,
            string owner,
            Dictionary<ushort, CombatDefinition> knownIds,
            List<string> errors
        )
        {
            if (definition == null)
            {
                errors.Add(owner + ": missing reference to " + kind);
                return;
            }

            if (knownIds.TryGetValue(definition.Id, out CombatDefinition known) == false)
                errors.Add(owner + ": reference to " + kind + " " + definition.Id + " is not listed in the catalog");
            else if (known != definition)
                errors.Add(owner + ": reference to " + kind + " " + definition.Id + " points to a different instance outside the catalog");
        }
    }
}
