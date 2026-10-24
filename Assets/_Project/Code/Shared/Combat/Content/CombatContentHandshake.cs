using System.Collections.Generic;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Net.Messages;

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

        public bool TryValidateClient(CombatCatalog localCatalog, CombatContentMessage serverMessage, out string error)
        {
            if (localCatalog == null)
            {
                error = "Client CombatCatalog is missing. Combat disabled.";

                return false;
            }

            List<string> errors = new List<string>();
            bool isLocalCatalogValid = _validator.TryValidate(localCatalog.Definitions, localCatalog.Aim, errors);

            if (isLocalCatalogValid == false)
            {
                string joinedErrors = string.Join("; ", errors);
                error = "Client CombatCatalog is invalid: " + joinedErrors;

                return false;
            }

            ulong localHash = _hash.Compute(localCatalog.Definitions, localCatalog.Aim);
            bool isHashMatching = localHash == serverMessage.Hash;

            if (isHashMatching == false)
            {
                error = "Combat content hash mismatch: server " + serverMessage.Hash + ", client " + localHash + ". Combat disabled.";

                return false;
            }

            error = null;

            return true;
        }
    }
}
