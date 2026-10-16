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

        public override byte HashTag => HASH_TAG;

        protected override void Validate(GoToPhaseReleaseRuleData rule, CombatActionDefinition action, int index, string owner, List<string> errors)
        {
            if (rule.Phase == ActionTriggerPhase.Windup)
                errors.Add(owner + ": отпускание не может вернуть действие в замах: его заменяет заряд");
            else if (CombatActionTimeline.HasPhase(action, rule.Phase) == false)
                errors.Add(owner + ": отпускание переводит в фазу " + rule.Phase + ", которой у действия нет");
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
