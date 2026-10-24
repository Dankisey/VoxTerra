using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class DamageEffectModule : CombatEffectModule<DamageCombatEffectData>
    {
        private const byte HASH_TAG = 1;
        private readonly CombatReferenceValidator _combatReferenceValidator;

        public DamageEffectModule(CombatReferenceValidator combatReferenceValidatorDependency)
        {
            _combatReferenceValidator = combatReferenceValidatorDependency;
        }

        public override byte HashTag => HASH_TAG;
        public override bool UsesDamageFilters => true;

        protected override void Validate(DamageCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            if (effect.Amount < 0f)
                errors.Add(owner + ": damage " + index + " cannot be negative");
            _combatReferenceValidator.ValidateReference(effect.DamageType, "damage type", owner, knownIds.DamageTypes, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, DamageCombatEffectData effect)
        {
            writer.AddFloat(effect.Amount);
            writer.AddDefinition(effect.DamageType);
            writer.AddBool(effect.IsIndirect);
        }

        protected override void EmitRequest(GameContext game, DamageCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            GameEntity request = game.CreateEntity();
            float amount = effect.Amount * context.Potency;
            ushort damageTypeId = default(CombatDefinitionIdReader).IdOf(effect.DamageType);

            request.AddDamageRequest(
                targetNetworkId,
                context.SourceNetworkId,
                amount,
                context.SourceKind,
                context.DefinitionId,
                effectId,
                damageTypeId,
                context.Tick,
                context.BatchId,
                effect.IsIndirect
            );
            request.isDamageHistoricalStateValidated = context.IsHistoricallyValidated;
            request.isDamageAtWeakSpot = context.IsAtWeakSpot;
        }
    }
}
