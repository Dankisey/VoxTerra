using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.Validation
{
    public static class CombatWeaponValidator
    {
        public static void Validate(WeaponDefinition weapon, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (weapon == null)
                return;

            switch (weapon)
            {
                case BowWeaponDefinition bow:
                    ValidateBow(bow, knownIds, errors);
                    break;

                case MeleeWeaponDefinition melee:
                    ValidateMelee(melee, knownIds, errors);
                    break;

                case CreatureWeaponDefinition:
                    break;

                default:
                    errors.Add("Weapon " + weapon.Id + ": unknown weapon kind");
                    break;
            }
        }

        private static void ValidateMelee(MeleeWeaponDefinition melee, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (melee.Strikes.Count == 0)
                errors.Add("Weapon " + melee.Id + ": no strikes");

            for (int i = 0; i < melee.Strikes.Count; i++)
            {
                ComboStrike strike = melee.Strikes[i];

                if (strike == null)
                {
                    errors.Add("Weapon " + melee.Id + ": null strike " + i);

                    continue;
                }

                ValidateStrike(strike, i, melee.Id, knownIds, errors);
            }
        }

        private static void ValidateStrike(
            ComboStrike strike,
            int index,
            ushort weaponId,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            string owner = "Weapon " + weaponId + ", strike " + index;
            CombatActionDefinition action = strike.Action;

            CombatEffectsValidator.ValidateReference(action, "combat action", owner, knownIds.Actions, errors);

            if (action == null)
                return;

            if (action.ActiveTicks <= 0)
                errors.Add("Weapon " + weaponId + ": invalid strike phases " + index);

            bool isContinueWindowOutsideFinish = strike.ContinueWindowTicks < 0 || strike.ContinueWindowTicks > action.FinishTicks;

            if (isContinueWindowOutsideFinish)
                errors.Add("Weapon " + weaponId + ": combo continuation window is outside strike commitment " + index);
        }

        private static void ValidateBow(BowWeaponDefinition bow, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            CombatEffectsValidator.ValidateReference(bow.Shot, "shot combat action", "Weapon " + bow.Id, knownIds.Actions, errors);
        }
    }
}
