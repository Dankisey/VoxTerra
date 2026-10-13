using System.Collections.Generic;
using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class DispelStatusEffectModule : CombatEffectModule<DispelStatusCombatEffectData>
    {
        private const byte HASH_TAG = 14;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(DispelStatusCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            CombatEffectsValidator.ValidateReference(effect.Status, "статус", owner, knownIds.Statuses, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, DispelStatusCombatEffectData effect)
        {
            writer.AddDefinition(effect.Status);
        }

        protected override void EmitRequest(GameContext game, DispelStatusCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            game.CreateEntity().AddStatusDispelRequest(targetNetworkId, CombatDefinition.IdOf(effect.Status));
        }
    }
}
