using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.InputRules
{
    public sealed class StartActionPressRuleModule : ActionPressRuleModule<StartActionPressRuleData>
    {
        private const byte HASH_TAG = 1;

        public override byte HashTag => HASH_TAG;
        public override bool StartsOnPress => true;

        protected override void Validate(StartActionPressRuleData rule, CombatActionDefinition action, int index, string owner, List<string> errors) { }
        protected override void WriteFields(CombatContentHashWriter writer, StartActionPressRuleData rule) { }
    }
}
