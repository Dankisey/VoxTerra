using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;

namespace _Project.Code.Shared.Combat.Validation
{
    public sealed class ActionInputRulesValidator
    {
        private readonly ActionInputRuleModules _actionInputRuleModules;
        private readonly ActionInputRules _actionInputRules;

        public ActionInputRulesValidator(ActionInputRuleModules actionInputRuleModulesDependency, ActionInputRules actionInputRulesDependency)
        {
            _actionInputRuleModules = actionInputRuleModulesDependency;
            _actionInputRules = actionInputRulesDependency;
        }

        public void Validate(CombatActionDefinition action, string owner, List<string> errors)
        {
            ValidatePressRules(action, owner, errors);
            ValidateHoldRules(action, owner, errors);
            ValidateReleaseRules(action, owner, errors);
        }

        private void ValidatePressRules(CombatActionDefinition action, string owner, List<string> errors)
        {
            IReadOnlyList<ActionPressRuleData> rules = action.PressRules;

            for (int index = 0; index < rules.Count; index++)
            {
                ActionPressRuleData rule = rules[index];

                if (rule == null)
                {
                    errors.Add(owner + ": press rule " + index + " is missing");

                    continue;
                }

                if (_actionInputRuleModules.TryGetPress(rule.GetType(), out ActionPressRuleModule module))
                    module.Validate(rule, action, index, owner, errors);
                else
                    errors.Add(owner + ": press rule " + index + " has an unknown kind");
            }
        }

        private void ValidateHoldRules(CombatActionDefinition action, string owner, List<string> errors)
        {
            IReadOnlyList<ActionHoldRuleData> rules = action.HoldRules;
            int charges = 0;
            int comboContinues = 0;

            for (int index = 0; index < rules.Count; index++)
            {
                ActionHoldRuleData rule = rules[index];

                if (rule == null)
                {
                    errors.Add(owner + ": hold rule " + index + " is missing");

                    continue;
                }

                if (_actionInputRuleModules.TryGetHold(rule.GetType(), out ActionHoldRuleModule module) == false)
                {
                    errors.Add(owner + ": hold rule " + index + " has an unknown kind");

                    continue;
                }

                if (module.ChargeOf(rule) != null)
                    charges++;

                if (module.ContinuesComboOnHold)
                    comboContinues++;

                module.Validate(rule, action, index, owner, errors);
            }

            if (charges > 1)
                errors.Add(owner + ": charge is defined more than once");

            if (charges > 0 && comboContinues > 0)
                errors.Add(owner + ": hold cannot both build charge and continue a combo");
        }

        private void ValidateReleaseRules(CombatActionDefinition action, string owner, List<string> errors)
        {
            IReadOnlyList<ActionReleaseRuleData> rules = action.ReleaseRules;
            bool isCharged = _actionInputRules.IsCharged(action);

            if (isCharged == false && rules.Count > 0)
                errors.Add(owner + ": release rules never run on an action without charge");

            for (int index = 0; index < rules.Count; index++)
            {
                ActionReleaseRuleData rule = rules[index];

                if (rule == null)
                {
                    errors.Add(owner + ": release rule " + index + " is missing");

                    continue;
                }

                if (_actionInputRuleModules.TryGetRelease(rule.GetType(), out ActionReleaseRuleModule module))
                    module.Validate(rule, action, index, owner, errors);
                else
                    errors.Add(owner + ": release rule " + index + " has an unknown kind");
            }

            bool hasReleasePhase = _actionInputRules.TryGetReleasePhase(action, out _);

            if (isCharged && hasReleasePhase == false)
                errors.Add(owner + ": charged action has no release transition and will do nothing");
        }
    }
}
