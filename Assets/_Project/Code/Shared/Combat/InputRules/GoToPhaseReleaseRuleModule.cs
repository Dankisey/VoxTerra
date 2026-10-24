using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Shared.Combat.InputRules
{
    public sealed class GoToPhaseReleaseRuleModule : ActionReleaseRuleModule<GoToPhaseReleaseRuleData>
    {
        private const byte HASH_TAG = 4;
        private readonly CombatActionPhaseReader _combatActionPhaseReader;

        public GoToPhaseReleaseRuleModule(CombatActionPhaseReader combatActionPhaseReaderDependency)
        {
            _combatActionPhaseReader = combatActionPhaseReaderDependency;
        }

        public override byte HashTag => HASH_TAG;

        protected override void Validate(GoToPhaseReleaseRuleData rule, CombatActionDefinition action, int index, string owner, List<string> errors)
        {
            if (rule.Phase == ActionTriggerPhase.Windup)
                errors.Add(owner + ": release cannot return to windup; charge replaces it");
            else if (_combatActionPhaseReader.HasPhase(action, rule.Phase) == false)
                errors.Add(owner + ": release switches to phase " + rule.Phase + ", which the action does not have");
        }

        protected override void WriteFields(CombatContentHashWriter writer, GoToPhaseReleaseRuleData rule)
        {
            writer.AddByte((byte)rule.Phase);
        }

        protected override bool TryGetReleasePhase(GoToPhaseReleaseRuleData rule, out ActionTriggerPhase phase)
        {
            phase = rule.Phase;

            return true;
        }
    }
}
