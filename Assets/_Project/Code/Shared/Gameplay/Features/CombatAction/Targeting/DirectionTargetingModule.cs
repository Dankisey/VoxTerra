using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    public sealed class DirectionTargetingModule : CombatTargetingModule<DirectionCombatTargetingData>
    {
        private const byte HASH_TAG = 3;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(DirectionCombatTargetingData targeting, string owner, List<string> errors)
        {
            if (targeting.Distance <= 0f)
                errors.Add(owner + ": direction distance должен быть положительным");
        }

        protected override void WriteFields(CombatContentHashWriter writer, DirectionCombatTargetingData targeting)
        {
            writer.AddFloat(targeting.Distance);
        }

        protected override void Resolve(DirectionCombatTargetingData targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
        {
            context.FindAimPoint(firing, targeting.Distance, ref targets);
        }

        protected override bool TryGetAimReach(DirectionCombatTargetingData targeting, out float reach)
        {
            reach = targeting.Distance;

            return true;
        }
    }
}
