using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;

namespace _Project.Code.Shared.Combat.Validation
{
    public static class CombatEffectsValidator
    {
        public static void ValidateRequired(
            IReadOnlyList<CombatEffectData> effects,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            if (effects.Count == 0)
                errors.Add(owner + ": effect list is empty");

            Validate(effects, owner, knownIds, errors);
        }

        public static void Validate(
            IReadOnlyList<CombatEffectData> effects,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            for (int i = 0; i < effects.Count; i++)
            {
                CombatEffectData effect = effects[i];

                if (effect == null)
                {
                    errors.Add(owner + ": effect " + i + " is missing");

                    continue;
                }

                ValidateEffect(effect, i, owner, knownIds, errors);
            }
        }

        public static void ValidateReference(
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

        private static void ValidateEffect(
            CombatEffectData effect,
            int index,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            if (CombatEffectModules.Default.TryGet(effect.GetType(), out CombatEffectModule module) == false)
            {
                errors.Add(owner + ": effect " + index + " has an unknown type");

                return;
            }

            module.Validate(effect, index, owner, knownIds, errors, isChargedAction: false);
        }

        public static void ValidateChargedShot(ChargedShotCombatEffectData shot, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            CombatEffectModules.Default.TryGet(typeof(ChargedShotCombatEffectData), out CombatEffectModule module);
            module.Validate(shot, index, owner, knownIds, errors, isChargedAction: true);
        }
    }
}
