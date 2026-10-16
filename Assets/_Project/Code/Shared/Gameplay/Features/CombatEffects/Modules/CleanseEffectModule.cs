using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class CleanseEffectModule : CombatEffectModule<CleanseCombatEffectData>
    {
        private const byte HASH_TAG = 15;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(CleanseCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
        }

        protected override void WriteFields(CombatContentHashWriter writer, CleanseCombatEffectData effect)
        {
        }

        protected override void EmitRequest(GameContext game, CleanseCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            game.CreateEntity().AddCleanseRequest(targetNetworkId);
        }
    }
}
