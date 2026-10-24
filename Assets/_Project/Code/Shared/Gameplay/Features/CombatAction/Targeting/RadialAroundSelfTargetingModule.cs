using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Validation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    public sealed class RadialAroundSelfTargetingModule : CombatTargetingModule<RadialAroundSelfCombatTargetingData>
    {
        private const byte HASH_TAG = 5;
        private const float BODY_MIDDLE_SHARE = 0.5f;
        private readonly CombatTargetLimitValidator _combatTargetLimitValidator;

        public RadialAroundSelfTargetingModule(CombatTargetLimitValidator combatTargetLimitValidatorDependency)
        {
            _combatTargetLimitValidator = combatTargetLimitValidatorDependency;
        }

        public override byte HashTag => HASH_TAG;

        protected override void Validate(RadialAroundSelfCombatTargetingData targeting, string owner, List<string> errors)
        {
            bool hasInvalidNumbers = targeting.Radius <= 0f || _combatTargetLimitValidator.IsTargetLimitOutOfRange(targeting.MaxTargets);

            if (hasInvalidNumbers)
                errors.Add(owner + ": invalid radius or max targets");
        }

        protected override void WriteFields(CombatContentHashWriter writer, RadialAroundSelfCombatTargetingData targeting)
        {
            writer.AddFloat(targeting.Radius);
            writer.AddInt(targeting.MaxTargets);
            writer.AddByte((byte)targeting.Side);
            writer.AddBool(targeting.IncludesSelf);
        }

        protected override void Resolve(RadialAroundSelfCombatTargetingData targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
        {
            float height = firing.Source.hasCapsuleShape ? firing.Source.capsuleShape.Height : 0f;
            float3 center = firing.SourceFeet + new float3(0f, height * BODY_MIDDLE_SHARE, 0f);
            CombatHitShape sphere = new CombatHitShape(CombatHitShapeType.Sphere, center, 0f, targeting.Radius, 0f, 0f, 0, 1f);
            CombatTargetQuery query = new CombatTargetQuery(sphere, firing.Source, firing.SourceNetworkId, targeting.Side, targeting.IncludesSelf, targeting.MaxTargets);
            context.Pick(query, firing, candidates, ref targets);
        }
    }
}
