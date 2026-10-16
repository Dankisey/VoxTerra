using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Shared.Combat.LastingEffects
{
    public sealed class ModifyStatLastingEffectModule : LastingEffectModule<ModifyStatLastingEffectData>
    {
        private const byte HASH_TAG = 1;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(ModifyStatLastingEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            CombatEffectsValidator.ValidateReference(effect.Stat, "стат", owner, knownIds.Stats, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, ModifyStatLastingEffectData effect)
        {
            writer.AddDefinition(effect.Stat);
            writer.AddFloat(effect.Add);
            writer.AddFloat(effect.Multiply);
            writer.AddByte((byte)effect.StackPolicy);
        }
    }
}
