using System.Collections.Generic;
using _Project.Code.Shared.Net;

namespace _Project.Code.Shared.Combat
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

            if (CombatCatalogValidation.TryValidate(localCatalog.Definitions, localCatalog.Aim, errors) == false)
            {
                error = "CombatCatalog клиента невалиден: " + string.Join("; ", errors);

                return false;
            }

            ulong localHash = CombatContentHash.Compute(localCatalog.Definitions, localCatalog.Aim);

            if (localHash != serverMessage.Hash)
            {
                error = "Combat content hash не совпал: сервер " + serverMessage.Hash + ", клиент " + localHash + ". Бой отключён.";

                return false;
            }

            error = null;

            return true;
        }
    }
}
