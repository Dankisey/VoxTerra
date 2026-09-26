using System;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;

namespace _Project.Code.Server.Features.Players
{
    /// <remarks>
    /// Опечатка в номере не ломает ни компиляцию, ни загрузку, а выглядит как способность, которая
    /// просто не запускается. Поэтому сервер с испорченным набором не поднимается вовсе.
    /// Ноль законен — это пустой слот.
    /// </remarks>
    public static class StartingAbilitiesValidator
    {
        private const ushort EMPTY_SLOT = 0;

        public static void Require(AbilityLoadout loadout, CombatCatalogData definitions)
        {
            RequireAbility(loadout.FirstId, "first", definitions);
            RequireAbility(loadout.SecondId, "second", definitions);
            RequireAbility(loadout.ThirdId, "third", definitions);
        }

        private static void RequireAbility(ushort abilityId, string slotName, CombatCatalogData definitions)
        {
            bool isEmpty = abilityId == EMPTY_SLOT;
            bool isKnown = definitions.AbilityById(abilityId) != null;

            if (isEmpty == false && isKnown == false)
                throw new InvalidOperationException($"PlayerSettings: в слоте {slotName} стоит способность {abilityId}, которой нет в CombatCatalog.");
        }
    }
}
