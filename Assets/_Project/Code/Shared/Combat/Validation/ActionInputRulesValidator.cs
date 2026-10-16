using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;

namespace _Project.Code.Shared.Combat.Validation
{
    /// <remarks>
    /// Ловит правила, которые молча ничего не сделают: отпускание у действия без заряда, заряд,
    /// из которого не выводит ни одно отпускание, удержание, означающее сразу два дела.
    /// </remarks>
    public static class ActionInputRulesValidator
    {
        public static void Validate(CombatActionDefinition action, string owner, List<string> errors)
        {
            ValidatePressRules(action, owner, errors);
            ValidateHoldRules(action, owner, errors);
            ValidateReleaseRules(action, owner, errors);
        }

        private static void ValidatePressRules(CombatActionDefinition action, string owner, List<string> errors)
        {
            IReadOnlyList<ActionPressRuleData> rules = action.PressRules;

            for (int index = 0; index < rules.Count; index++)
            {
                ActionPressRuleData rule = rules[index];

                if (rule == null)
                {
                    errors.Add(owner + ": правило нажатия " + index + " потеряно или не задано");

                    continue;
                }

                if (ActionInputRuleModules.Default.TryGetPress(rule.GetType(), out ActionPressRuleModule module))
                    module.Validate(rule, action, index, owner, errors);
                else
                    errors.Add(owner + ": правило нажатия " + index + " неизвестного вида");
            }
        }

        /// <remarks>
        /// Заряд и продолжение связки вместе означали бы, что одно и то же удержание и натягивает,
        /// и бьёт следующим ударом.
        /// </remarks>
        private static void ValidateHoldRules(CombatActionDefinition action, string owner, List<string> errors)
        {
            IReadOnlyList<ActionHoldRuleData> rules = action.HoldRules;
            int charges = 0;
            int comboContinues = 0;

            for (int index = 0; index < rules.Count; index++)
            {
                ActionHoldRuleData rule = rules[index];

                if (rule == null)
                {
                    errors.Add(owner + ": правило удержания " + index + " потеряно или не задано");

                    continue;
                }

                if (ActionInputRuleModules.Default.TryGetHold(rule.GetType(), out ActionHoldRuleModule module) == false)
                {
                    errors.Add(owner + ": правило удержания " + index + " неизвестного вида");

                    continue;
                }

                if (module.ChargeOf(rule) != null)
                    charges++;

                if (module.ContinuesComboOnHold)
                    comboContinues++;

                module.Validate(rule, action, index, owner, errors);
            }

            if (charges > 1)
                errors.Add(owner + ": заряд задан больше одного раза");

            if (charges > 0 && comboContinues > 0)
                errors.Add(owner + ": удержание не может и копить заряд, и продолжать связку");
        }

        private static void ValidateReleaseRules(CombatActionDefinition action, string owner, List<string> errors)
        {
            IReadOnlyList<ActionReleaseRuleData> rules = action.ReleaseRules;
            bool isCharged = ActionInputRules.IsCharged(action);

            if (isCharged == false && rules.Count > 0)
                errors.Add(owner + ": правила отпускания у действия, которое заряд не копит, не сработают никогда");

            for (int index = 0; index < rules.Count; index++)
            {
                ActionReleaseRuleData rule = rules[index];

                if (rule == null)
                {
                    errors.Add(owner + ": правило отпускания " + index + " потеряно или не задано");

                    continue;
                }

                if (ActionInputRuleModules.Default.TryGetRelease(rule.GetType(), out ActionReleaseRuleModule module))
                    module.Validate(rule, action, index, owner, errors);
                else
                    errors.Add(owner + ": правило отпускания " + index + " неизвестного вида");
            }

            bool hasReleasePhase = ActionInputRules.TryGetReleasePhase(action, out _);

            if (isCharged && hasReleasePhase == false)
                errors.Add(owner + ": действие с зарядом никуда не переходит по отпусканию и кончится ничем");
        }
    }
}
