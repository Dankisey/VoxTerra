using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Shared.Combat.InputRules
{
    public sealed class ActionInputRules
    {
        private readonly ActionInputRuleModules _actionInputRuleModules;

        public ActionInputRules(ActionInputRuleModules actionInputRuleModulesDependency)
        {
            _actionInputRuleModules = actionInputRuleModulesDependency;
        }

        public bool StartsOnPress(CombatActionDefinition definition)
        {
            if (definition == null)
                return false;

            IReadOnlyList<ActionPressRuleData> rules = definition.PressRules;

            for (int index = 0; index < rules.Count; index++)
            {
                ActionPressRuleData rule = rules[index];
                ActionPressRuleModule module = null;
                bool hasModule = rule != null && _actionInputRuleModules.TryGetPress(rule.GetType(), out module);

                if (hasModule && module.StartsOnPress)
                    return true;
            }

            return false;
        }

        public ChargeHoldRuleData ChargeOf(CombatActionDefinition definition)
        {
            if (definition == null)
                return null;

            IReadOnlyList<ActionHoldRuleData> rules = definition.HoldRules;

            for (int index = 0; index < rules.Count; index++)
            {
                ActionHoldRuleData rule = rules[index];
                ActionHoldRuleModule module = null;
                bool hasModule = rule != null && _actionInputRuleModules.TryGetHold(rule.GetType(), out module);

                if (hasModule == false)
                    continue;

                ChargeHoldRuleData charge = module.ChargeOf(rule);

                if (charge != null)
                    return charge;
            }

            return null;
        }

        public bool IsCharged(CombatActionDefinition definition)
        {
            return ChargeOf(definition) != null;
        }

        public bool ContinuesComboOnHold(CombatActionDefinition definition)
        {
            if (definition == null)
                return false;

            IReadOnlyList<ActionHoldRuleData> rules = definition.HoldRules;

            for (int index = 0; index < rules.Count; index++)
            {
                ActionHoldRuleData rule = rules[index];
                ActionHoldRuleModule module = null;
                bool hasModule = rule != null && _actionInputRuleModules.TryGetHold(rule.GetType(), out module);

                if (hasModule && module.ContinuesComboOnHold)
                    return true;
            }

            return false;
        }

        public bool IsCancelledOnRelease(CombatActionDefinition definition, uint chargeTicks)
        {
            if (definition == null)
                return true;

            IReadOnlyList<ActionReleaseRuleData> rules = definition.ReleaseRules;

            for (int index = 0; index < rules.Count; index++)
            {
                ActionReleaseRuleData rule = rules[index];
                ActionReleaseRuleModule module = null;
                bool hasModule = rule != null && _actionInputRuleModules.TryGetRelease(rule.GetType(), out module);

                if (hasModule && module.IsCancelledOnRelease(rule, chargeTicks))
                    return true;
            }

            return false;
        }

        public bool TryGetReleasePhase(CombatActionDefinition definition, out ActionTriggerPhase phase)
        {
            phase = ActionTriggerPhase.Active;

            if (definition == null)
                return false;

            IReadOnlyList<ActionReleaseRuleData> rules = definition.ReleaseRules;

            for (int index = 0; index < rules.Count; index++)
            {
                ActionReleaseRuleData rule = rules[index];
                ActionReleaseRuleModule module = null;
                bool hasModule = rule != null && _actionInputRuleModules.TryGetRelease(rule.GetType(), out module);

                if (hasModule && module.TryGetReleasePhase(rule, out ActionTriggerPhase releasePhase))
                {
                    phase = releasePhase;

                    return true;
                }
            }

            return false;
        }
    }
}
