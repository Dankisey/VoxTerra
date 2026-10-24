using System;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Ability;

namespace _Project.Code.Server.Features.Players
{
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
                throw new InvalidOperationException($"PlayerSettings: slot {slotName} contains ability {abilityId}, which is missing from CombatCatalog.");
        }
    }
}
