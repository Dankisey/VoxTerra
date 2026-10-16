using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.InputRules
{
    public sealed class CancelBelowChargeReleaseRuleModule : ActionReleaseRuleModule<CancelBelowChargeReleaseRuleData>
    {
        private const byte HASH_TAG = 5;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(CancelBelowChargeReleaseRuleData rule, CombatActionDefinition action, int index, string owner, List<string> errors)
        {
            if (rule.MinChargeTicks < 0)
                errors.Add(owner + ": порог отмены по заряду не может быть отрицательным");
        }

        protected override void WriteFields(CombatContentHashWriter writer, CancelBelowChargeReleaseRuleData rule)
        {
            writer.AddInt(rule.MinChargeTicks);
        }

        protected override bool IsCancelledOnRelease(CancelBelowChargeReleaseRuleData rule, uint chargeTicks)
        {
            return chargeTicks < (uint)rule.MinChargeTicks;
        }
    }
}
