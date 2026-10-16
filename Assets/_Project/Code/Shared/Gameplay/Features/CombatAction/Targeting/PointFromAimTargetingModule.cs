using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    public sealed class PointFromAimTargetingModule : CombatTargetingModule<PointFromAimCombatTargetingData>
    {
        private const byte HASH_TAG = 4;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(PointFromAimCombatTargetingData targeting, string owner, List<string> errors)
        {
            if (targeting.MaxDistance <= 0f)
                errors.Add(owner + ": aim distance должен быть положительным");
        }

        protected override void WriteFields(CombatContentHashWriter writer, PointFromAimCombatTargetingData targeting)
        {
            writer.AddFloat(targeting.MaxDistance);
        }

        protected override void Resolve(PointFromAimCombatTargetingData targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
        {
            context.FindAimPoint(firing, targeting.MaxDistance, ref targets);
        }

        protected override bool TryGetAimReach(PointFromAimCombatTargetingData targeting, out float reach)
        {
            reach = targeting.MaxDistance;

            return true;
        }
    }
}
