using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class ThrowHeldBodyEffectModule : CombatEffectModule<ThrowHeldBodyCombatEffectData>
    {
        private const byte HASH_TAG = 19;
        private readonly CombatReferenceValidator _combatReferenceValidator;

        public ThrowHeldBodyEffectModule(CombatReferenceValidator combatReferenceValidatorDependency)
        {
            _combatReferenceValidator = combatReferenceValidatorDependency;
        }

        public override byte HashTag => HASH_TAG;

        protected override void Validate(ThrowHeldBodyCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            if (effect.MaxLaunchSpeed <= 0f)
                errors.Add(owner + ": throw speed " + index + " must be positive");
            _combatReferenceValidator.ValidateReference(effect.HitEffects, "thrown body hit effect set", owner, knownIds.EffectSets, errors);
            _combatReferenceValidator.ValidateReference(effect.LandingEffects, "thrown body landing effect set", owner, knownIds.EffectSets, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, ThrowHeldBodyCombatEffectData effect)
        {
            writer.AddFloat(effect.LaunchAngleDegrees);
            writer.AddFloat(effect.MaxLaunchSpeed);
            writer.AddFloat(effect.LeadShare);
            writer.AddInt(effect.MaxLeadTicks);
            writer.AddDefinition(effect.HitEffects);
            writer.AddDefinition(effect.LandingEffects);
        }

        protected override void EmitRequest(GameContext game, ThrowHeldBodyCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            game.CreateEntity().AddThrowHeldBodyRequest(
                context.SourceNetworkId,
                effect.LaunchAngleDegrees,
                effect.MaxLaunchSpeed,
                effect.LeadShare,
                effect.MaxLeadTicks,
                default(CombatDefinitionIdReader).IdOf(effect.HitEffects),
                default(CombatDefinitionIdReader).IdOf(effect.LandingEffects)
            );
        }
    }
}
