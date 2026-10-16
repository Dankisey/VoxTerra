using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.InputRules
{
    public sealed class ChargeHoldRuleModule : ActionHoldRuleModule<ChargeHoldRuleData>
    {
        private const byte HASH_TAG = 2;
        private const float MAX_MOVEMENT_MULTIPLIER = 1f;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(ChargeHoldRuleData rule, CombatActionDefinition action, int index, string owner, List<string> errors)
        {
            bool hasInvalidTicks = rule.MinChargeTicks < 0 || rule.MaxChargeTicks < rule.MinChargeTicks;

            if (hasInvalidTicks)
                errors.Add(owner + ": неверные тики заряда в правиле удержания " + index);

            bool hasInvalidMovement = rule.MovementMultiplier < 0f || rule.MovementMultiplier > MAX_MOVEMENT_MULTIPLIER;

            if (hasInvalidMovement)
                errors.Add(owner + ": доля скорости при заряде вне 0..1 в правиле удержания " + index);
        }

        protected override void WriteFields(CombatContentHashWriter writer, ChargeHoldRuleData rule)
        {
            writer.AddInt(rule.MinChargeTicks);
            writer.AddInt(rule.MaxChargeTicks);
            writer.AddFloat(rule.MovementMultiplier);
        }

        protected override ChargeHoldRuleData ChargeOf(ChargeHoldRuleData rule)
        {
            return rule;
        }
    }
}
