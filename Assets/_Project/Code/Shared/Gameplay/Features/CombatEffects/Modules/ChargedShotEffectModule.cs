using System.Collections.Generic;
using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class ChargedShotEffectModule : CombatEffectModule<ChargedShotCombatEffectData>
    {
        private const byte HASH_TAG = 16;

        public override byte HashTag => HASH_TAG;
        public override CombatEffectRequestKind RequestKind => CombatEffectRequestKind.ChargedShot;

        protected override void Validate(ChargedShotCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            if (isChargedAction == false)
            {
                errors.Add(owner + ": выстрел из заряда " + index + " живёт только в инструкции действия с зарядом");

                return;
            }

            bool hasInvalidCurves = effect.MinSpeed < 0f
                || effect.MaxSpeed < effect.MinSpeed
                || effect.MinDamageMultiplier < 0f
                || effect.MaxDamageMultiplier < effect.MinDamageMultiplier;

            if (hasInvalidCurves)
                errors.Add(owner + ": неверные кривые скорости или урона выстрела из заряда " + index);

            CombatEffectsValidator.ValidateReference(effect.Projectile, "снаряд", owner, knownIds.Projectiles, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, ChargedShotCombatEffectData effect)
        {
            writer.AddDefinition(effect.Projectile);
            writer.AddFloat(effect.MinSpeed);
            writer.AddFloat(effect.MaxSpeed);
            writer.AddFloat(effect.MinDamageMultiplier);
            writer.AddFloat(effect.MaxDamageMultiplier);
        }

        protected override void EmitRequest(GameContext game, ChargedShotCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            throw new System.InvalidOperationException("Charged shots are emitted by LaunchChargedShotsSystem.");
        }
    }
}
