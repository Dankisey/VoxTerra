using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class PercentHealEffectModule : CombatEffectModule<PercentHealCombatEffectData>
    {
        private const byte HASH_TAG = 17;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(PercentHealCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            bool isValidShare = effect.MaxHealthShare >= 0f
                && float.IsNaN(effect.MaxHealthShare) == false
                && float.IsInfinity(effect.MaxHealthShare) == false;

            if (isValidShare == false)
                errors.Add(owner + ": доля процентного лечения " + index + " должна быть конечной и неотрицательной");
        }

        protected override void WriteFields(CombatContentHashWriter writer, PercentHealCombatEffectData effect)
        {
            writer.AddFloat(effect.MaxHealthShare);
        }

        protected override void EmitRequest(GameContext game, PercentHealCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            float share = effect.MaxHealthShare * context.Potency;
            game.CreateEntity().AddHealRequest(targetNetworkId, context.SourceNetworkId, share, HealAmountKind.MaxHealthShare);
        }
    }
}
