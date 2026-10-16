using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class HealEffectModule : CombatEffectModule<HealCombatEffectData>
    {
        private const byte HASH_TAG = 2;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(HealCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            if (effect.Amount < 0f)
                errors.Add(owner + ": лечение " + index + " не может быть отрицательным");
        }

        protected override void WriteFields(CombatContentHashWriter writer, HealCombatEffectData effect)
        {
            writer.AddFloat(effect.Amount);
        }

        protected override void EmitRequest(GameContext game, HealCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            float amount = effect.Amount * context.Potency;
            game.CreateEntity().AddHealRequest(targetNetworkId, context.SourceNetworkId, amount, HealAmountKind.Absolute);
        }
    }
}
