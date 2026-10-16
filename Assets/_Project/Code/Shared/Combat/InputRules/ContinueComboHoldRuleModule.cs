using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.InputRules
{
    public sealed class ContinueComboHoldRuleModule : ActionHoldRuleModule<ContinueComboHoldRuleData>
    {
        private const byte HASH_TAG = 3;

        public override byte HashTag => HASH_TAG;
        public override bool ContinuesComboOnHold => true;

        protected override void Validate(ContinueComboHoldRuleData rule, CombatActionDefinition action, int index, string owner, List<string> errors) { }
        protected override void WriteFields(CombatContentHashWriter writer, ContinueComboHoldRuleData rule) { }
    }
}
