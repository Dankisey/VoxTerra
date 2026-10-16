using System.Collections.Generic;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Net.Messages;

namespace _Project.Code.Shared.Combat.Content
{
    /// <summary>Проверяет, что клиент предсказывает бой по тем же данным, что и сервер.</summary>
    public static class CombatContentHandshake
    {
        public static bool TryValidateClient(CombatCatalog localCatalog, CombatContentMessage serverMessage, out string error)
        {
            if (localCatalog == null)
            {
                error = "У клиента не задан CombatCatalog. Бой отключён.";

                return false;
            }

            List<string> errors = new List<string>();
            bool isLocalCatalogValid = CombatCatalogValidator.TryValidate(localCatalog.Definitions, localCatalog.Aim, errors);

            if (isLocalCatalogValid == false)
            {
                string joinedErrors = string.Join("; ", errors);
                error = "CombatCatalog клиента невалиден: " + joinedErrors;

                return false;
            }

            ulong localHash = CombatContentHash.Compute(localCatalog.Definitions, localCatalog.Aim);
            bool isHashMatching = localHash == serverMessage.Hash;

            if (isHashMatching == false)
            {
                error = "Combat content hash не совпал: сервер " + serverMessage.Hash + ", клиент " + localHash + ". Бой отключён.";

                return false;
            }

            error = null;

            return true;
        }
    }
}
