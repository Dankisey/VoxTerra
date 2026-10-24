using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class DispelStatusEffectModule : CombatEffectModule<DispelStatusCombatEffectData>
    {
        private const byte HASH_TAG = 14;
        private readonly CombatReferenceValidator _combatReferenceValidator;

        public DispelStatusEffectModule(CombatReferenceValidator combatReferenceValidatorDependency)
        {
            _combatReferenceValidator = combatReferenceValidatorDependency;
        }

        public override byte HashTag => HASH_TAG;

        protected override void Validate(DispelStatusCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            _combatReferenceValidator.ValidateReference(effect.Status, "status", owner, knownIds.Statuses, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, DispelStatusCombatEffectData effect)
        {
            writer.AddDefinition(effect.Status);
        }

        protected override void EmitRequest(GameContext game, DispelStatusCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            game.CreateEntity().AddStatusDispelRequest(targetNetworkId, default(CombatDefinitionIdReader).IdOf(effect.Status));
        }
    }
}
