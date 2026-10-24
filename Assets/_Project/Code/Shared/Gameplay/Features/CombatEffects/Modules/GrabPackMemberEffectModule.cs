using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class GrabPackMemberEffectModule : CombatEffectModule<GrabPackMemberCombatEffectData>
    {
        private const byte HASH_TAG = 18;
        private readonly CombatReferenceValidator _combatReferenceValidator;

        public GrabPackMemberEffectModule(CombatReferenceValidator combatReferenceValidatorDependency)
        {
            _combatReferenceValidator = combatReferenceValidatorDependency;
        }

        public override byte HashTag => HASH_TAG;

        protected override void Validate(GrabPackMemberCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            if (effect.Reach <= 0f)
                errors.Add(owner + ": grab reach " + index + " must be positive");

            if (effect.ReachTicks < 0)
                errors.Add(owner + ": grab hand " + index + " cannot extend for fewer than zero ticks");

            if (effect.LiftTicks <= 0)
                errors.Add(owner + ": grab lift " + index + " must last at least one tick");
            _combatReferenceValidator.ValidateReference(effect.EmptyHandAction, "empty hand action", owner, knownIds.Actions, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, GrabPackMemberCombatEffectData effect)
        {
            writer.AddFloat(effect.Reach);
            writer.AddFloat(effect.HandPoint.x);
            writer.AddFloat(effect.HandPoint.y);
            writer.AddFloat(effect.HandPoint.z);
            writer.AddFloat(effect.HoldPoint.x);
            writer.AddFloat(effect.HoldPoint.y);
            writer.AddFloat(effect.HoldPoint.z);
            writer.AddInt(effect.ReachTicks);
            writer.AddInt(effect.LiftTicks);
            writer.AddDefinition(effect.EmptyHandAction);
        }

        protected override void EmitRequest(GameContext game, GrabPackMemberCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            game.CreateEntity().AddGrabBodyRequest(
                context.SourceNetworkId,
                effect.Reach,
                effect.HandPoint,
                effect.HoldPoint,
                effect.ReachTicks,
                effect.LiftTicks,
                default(CombatDefinitionIdReader).IdOf(effect.EmptyHandAction)
            );
        }
    }
}
