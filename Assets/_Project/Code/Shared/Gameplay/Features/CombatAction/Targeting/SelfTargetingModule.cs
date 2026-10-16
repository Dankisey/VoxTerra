using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    public sealed class SelfTargetingModule : CombatTargetingModule<SelfCombatTargetingData>
    {
        private const byte HASH_TAG = 1;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(SelfCombatTargetingData targeting, string owner, List<string> errors)
        {
        }

        protected override void WriteFields(CombatContentHashWriter writer, SelfCombatTargetingData targeting)
        {
        }

        protected override void Resolve(SelfCombatTargetingData targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
        {
            targets.TryAdd(firing.SourceNetworkId);
        }
    }
}
