using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;

namespace _Project.Code.Shared.Combat.LastingEffects
{
    public sealed class LifestealLastingEffectModule : LastingEffectModule<LifestealLastingEffectData>
    {
        private const byte HASH_TAG = 5;
        private const float MAX_FRACTION = 1f;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(LifestealLastingEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            bool isFractionOutOfRange = effect.Fraction < 0f || effect.Fraction > MAX_FRACTION;

            if (isFractionOutOfRange)
                errors.Add(owner + ": доля lifesteal " + index + " должна быть от нуля до единицы");
        }

        protected override void WriteFields(CombatContentHashWriter writer, LifestealLastingEffectData effect)
        {
            writer.AddFloat(effect.Fraction);
        }
    }
}
