using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    public sealed class AimedTargetModule : CombatTargetingModule<AimedTargetCombatTargetingData>
    {
        private const byte HASH_TAG = 7;

        public override byte HashTag => HASH_TAG;
        public override bool CanPredictAim => false;

        protected override void Validate(AimedTargetCombatTargetingData targeting, string owner, List<string> errors)
        {
            if (targeting.MaxDistance <= 0f)
                errors.Add(owner + ": aimed target distance должен быть положительным");
        }

        protected override void WriteFields(CombatContentHashWriter writer, AimedTargetCombatTargetingData targeting)
        {
            writer.AddFloat(targeting.MaxDistance);
            writer.AddByte((byte)targeting.Side);
        }

        protected override void Resolve(AimedTargetCombatTargetingData targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
        {
            context.FindAimedTarget(firing, targeting, ref targets);
        }
    }
}
