using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;

namespace _Project.Code.Shared.Combat.Validation
{
    public sealed class CombatEffectsValidator
    {
        private readonly CombatEffectModules _combatEffectModules;

        public CombatEffectsValidator(CombatEffectModules combatEffectModulesDependency)
        {
            _combatEffectModules = combatEffectModulesDependency;
        }

        public void ValidateRequired(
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

        public void Validate(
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

        private void ValidateEffect(
            CombatEffectData effect,
            int index,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            if (_combatEffectModules.TryGet(effect.GetType(), out CombatEffectModule module) == false)
            {
                errors.Add(owner + ": effect " + index + " has an unknown type");

                return;
            }

            module.Validate(effect, index, owner, knownIds, errors, isChargedAction: false);
        }

        public void ValidateChargedShot(ChargedShotCombatEffectData shot, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            _combatEffectModules.TryGet(typeof(ChargedShotCombatEffectData), out CombatEffectModule module);
            module.Validate(shot, index, owner, knownIds, errors, isChargedAction: true);
        }
    }
}
