using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class KnockbackEffectModule : CombatEffectModule<KnockbackCombatEffectData>
    {
        private const byte HASH_TAG = 6;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(KnockbackCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            if (effect.Force < 0f)
                errors.Add(owner + ": сила knockback " + index + " не может быть отрицательной");

            if (effect.LiftShare < 0f)
                errors.Add(owner + ": вертикаль knockback " + index + " не может быть отрицательной");
        }

        protected override void WriteFields(CombatContentHashWriter writer, KnockbackCombatEffectData effect)
        {
            writer.AddFloat(effect.Force);
            writer.AddByte((byte)effect.Direction);
            writer.AddFloat(effect.LiftShare);
        }

        protected override void EmitRequest(GameContext game, KnockbackCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            Unity.Mathematics.float3 direction = KnockbackDirectionFinder.Find(game, context, effect, targetNetworkId);
            float force = effect.Force * context.Potency;

            game.CreateEntity().AddKnockbackRequest(targetNetworkId, context.SourceNetworkId, direction, force);
        }
    }
}
