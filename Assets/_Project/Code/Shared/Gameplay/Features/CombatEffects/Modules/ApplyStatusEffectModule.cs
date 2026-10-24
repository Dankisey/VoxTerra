using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class ApplyStatusEffectModule : CombatEffectModule<ApplyStatusCombatEffectData>
    {
        private const byte HASH_TAG = 3;
        private readonly CombatReferenceValidator _combatReferenceValidator;

        public ApplyStatusEffectModule(CombatReferenceValidator combatReferenceValidatorDependency)
        {
            _combatReferenceValidator = combatReferenceValidatorDependency;
        }

        public override byte HashTag => HASH_TAG;

        protected override void Validate(ApplyStatusCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            if (effect.Potency < 0f)
                errors.Add(owner + ": status potency " + index + " cannot be negative");
            _combatReferenceValidator.ValidateReference(effect.Status, "status", owner, knownIds.Statuses, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, ApplyStatusCombatEffectData effect)
        {
            writer.AddDefinition(effect.Status);
            writer.AddFloat(effect.Potency);
        }

        protected override void EmitRequest(GameContext game, ApplyStatusCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            ushort statusId = default(CombatDefinitionIdReader).IdOf(effect.Status);
            game.CreateEntity().AddStatusApplyRequest(targetNetworkId, context.SourceNetworkId, statusId, effect.Potency, context.Tick);
        }
    }
}
