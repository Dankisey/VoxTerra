using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.LastingEffects;

namespace _Project.Code.Shared.Combat.Validation
{
    public sealed class LastingEffectsValidator
    {
        private const int MAX_PARRY_WINDOWS = 1;
        private readonly LastingEffectModules _modules;

        public LastingEffectsValidator(LastingEffectModules modules)
        {
            _modules = modules;
        }

        public void Validate(
            IReadOnlyList<LastingEffectData> effects,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            int parryWindowCount = 0;

            for (int index = 0; index < effects.Count; index++)
            {
                LastingEffectData effect = effects[index];

                if (effect == null)
                {
                    errors.Add(owner + ": lasting effect " + index + " is missing");

                    continue;
                }

                if (effect is ParryWindowLastingEffectData)
                    parryWindowCount++;

                ValidateEffect(effect, index, owner, knownIds, errors);
            }

            if (parryWindowCount > MAX_PARRY_WINDOWS)
                errors.Add(owner + ": more than one parry window in one status");
        }

        private void ValidateEffect(
            LastingEffectData effect,
            int index,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            if (_modules.TryGet(effect.GetType(), out LastingEffectModule module))
                module.Validate(effect, index, owner, knownIds, errors);
            else
                errors.Add(owner + ": lasting effect " + index + " has an unknown type");
        }
    }
}
