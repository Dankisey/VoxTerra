using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Shared.Combat.LastingEffects
{
    public sealed class ParryWindowLastingEffectModule : LastingEffectModule<ParryWindowLastingEffectData>
    {
        private const byte HASH_TAG = 4;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(ParryWindowLastingEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (effect.Reply != null)
                CombatEffectsValidator.ValidateReference(effect.Reply, "ответ парирования", owner, knownIds.EffectSets, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, ParryWindowLastingEffectData effect)
        {
            writer.AddDefinition(effect.Reply);
        }
    }
}
