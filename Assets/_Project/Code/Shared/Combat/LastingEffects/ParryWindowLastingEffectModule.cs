using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Shared.Combat.LastingEffects
{
    public sealed class ParryWindowLastingEffectModule : LastingEffectModule<ParryWindowLastingEffectData>
    {
        private const byte HASH_TAG = 4;
        private readonly CombatReferenceValidator _combatReferenceValidator;

        public ParryWindowLastingEffectModule(CombatReferenceValidator combatReferenceValidatorDependency)
        {
            _combatReferenceValidator = combatReferenceValidatorDependency;
        }

        public override byte HashTag => HASH_TAG;

        protected override void Validate(ParryWindowLastingEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (effect.Reply != null)
                _combatReferenceValidator.ValidateReference(effect.Reply, "parry reply", owner, knownIds.EffectSets, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, ParryWindowLastingEffectData effect)
        {
            writer.AddDefinition(effect.Reply);
        }
    }
}
