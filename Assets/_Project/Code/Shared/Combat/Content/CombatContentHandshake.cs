using System.Collections.Generic;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Shared.Combat.Content
{
    public sealed class CombatContentHandshake
    {
        private readonly CombatCatalogValidator _validator;
        private readonly CombatContentHash _hash;

        public CombatContentHandshake(CombatCatalogValidator validator, CombatContentHash hash)
        {
            _validator = validator;
            _hash = hash;
        }

        public bool TryComputeHash(CombatCatalog catalog, out ulong hash, out string error)
        {
            hash = 0;

            if (catalog == null)
            {
                error = "CombatCatalog is missing.";

                return false;
            }

            List<string> errors = new List<string>();
            bool isCatalogValid = _validator.TryValidate(catalog.Definitions, catalog.Aim, errors);

            if (isCatalogValid == false)
            {
                string joinedErrors = string.Join("; ", errors);
                error = "CombatCatalog is invalid: " + joinedErrors;

                return false;
            }

            hash = _hash.Compute(catalog.Definitions, catalog.Aim);
            error = null;

            return true;
        }
    }
}
