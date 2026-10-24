using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Validation;

using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    public sealed class TargetsInVolumeTargetingModule : CombatTargetingModule<TargetsInVolumeCombatTargetingData>
    {
        private const byte HASH_TAG = 6;
        private readonly CombatHitShapeValidator _combatHitShapeValidator;
        private readonly CombatTargetLimitValidator _combatTargetLimitValidator;

        public TargetsInVolumeTargetingModule(
            CombatHitShapeValidator combatHitShapeValidatorDependency,
            CombatTargetLimitValidator combatTargetLimitValidatorDependency
        )
        {
            _combatHitShapeValidator = combatHitShapeValidatorDependency;
            _combatTargetLimitValidator = combatTargetLimitValidatorDependency;
        }

        public override byte HashTag => HASH_TAG;

        protected override void Validate(TargetsInVolumeCombatTargetingData targeting, string owner, List<string> errors)
        {
            bool isVolumeMissingOrOverLimit = targeting.Volume == null || _combatTargetLimitValidator.IsTargetLimitOutOfRange(targeting.MaxTargets);

            if (isVolumeMissingOrOverLimit)
                errors.Add(owner + ": volume is missing or max targets is out of range");
            else
                _combatHitShapeValidator.ValidateSize(targeting.Volume, owner + " targeting", errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, TargetsInVolumeCombatTargetingData targeting)
        {
            writer.AddHitShape(targeting.Volume);
            writer.AddInt(targeting.MaxTargets);
            writer.AddByte((byte)targeting.Side);
            writer.AddBool(targeting.IncludesSelf);
        }

        protected override void Resolve(TargetsInVolumeCombatTargetingData targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
        {
            if (targeting.Volume == null)
                return;

            CombatHitShape shape = targeting.Volume.ToWorld(firing.SourceFeet, firing.Action.LockedYaw);
            CombatTargetQuery query = new CombatTargetQuery(shape, firing.Source, firing.SourceNetworkId, targeting.Side, targeting.IncludesSelf, targeting.MaxTargets);
            context.Pick(query, firing, candidates, ref targets);
        }

        protected override bool TryGetTargetVolume(TargetsInVolumeCombatTargetingData targeting, out CombatHitShapeDefinition volume)
        {
            volume = targeting.Volume;

            return volume != null;
        }
    }
}
