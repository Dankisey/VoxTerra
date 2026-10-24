using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    public sealed class StrikeVolumeTargetingModule : CombatTargetingModule<StrikeVolumeCombatTargetingData>
    {
        private const byte HASH_TAG = 8;
        private readonly CombatHitShapeValidator _combatHitShapeValidator;

        public StrikeVolumeTargetingModule(CombatHitShapeValidator combatHitShapeValidatorDependency)
        {
            _combatHitShapeValidator = combatHitShapeValidatorDependency;
        }

        public override byte HashTag => HASH_TAG;

        protected override void Validate(StrikeVolumeCombatTargetingData targeting, string owner, List<string> errors)
        {
            if (targeting.Volume == null)
                errors.Add(owner + ": strike volume is missing");
        }

        protected override void ValidateInstruction(StrikeVolumeCombatTargetingData targeting, ActionInstructionData instruction, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            _combatHitShapeValidator.ValidateStrike(targeting.Volume, instruction.Effects, owner, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, StrikeVolumeCombatTargetingData targeting)
        {
            writer.AddHitShape(targeting.Volume);
        }

        protected override void Resolve(StrikeVolumeCombatTargetingData targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
        {
            throw new InvalidOperationException("A strike must be resolved by StrikeVolumeJudge.");
        }

        protected override bool TryGetStrikeVolume(StrikeVolumeCombatTargetingData targeting, out CombatHitShapeDefinition volume)
        {
            volume = targeting.Volume;

            return true;
        }
    }
}
