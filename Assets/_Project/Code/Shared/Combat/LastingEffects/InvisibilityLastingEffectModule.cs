using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;

namespace _Project.Code.Shared.Combat.LastingEffects
{
    public sealed class InvisibilityLastingEffectModule : LastingEffectModule<InvisibilityLastingEffectData>
    {
        private const byte HASH_TAG = 3;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(InvisibilityLastingEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
        }

        protected override void WriteFields(CombatContentHashWriter writer, InvisibilityLastingEffectData effect)
        {
        }
    }
}
