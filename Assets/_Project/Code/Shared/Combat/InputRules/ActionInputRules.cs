using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Shared.Combat.InputRules
{
    public static class ActionInputRules
    {
        public static bool StartsOnPress(CombatActionDefinition definition)
        {
            if (definition == null)
                return false;

            foreach (ActionPressRuleData rule in definition.PressRules)
            {
                ActionPressRuleModule module = null;
                bool hasModule = rule != null && ActionInputRuleModules.Default.TryGetPress(rule.GetType(), out module);

                if (hasModule && module.StartsOnPress)
                    return true;
            }

            return false;
        }

        public static ChargeHoldRuleData ChargeOf(CombatActionDefinition definition)
        {
            if (definition == null)
                return null;

            foreach (ActionHoldRuleData rule in definition.HoldRules)
            {
                ActionHoldRuleModule module = null;
                bool hasModule = rule != null && ActionInputRuleModules.Default.TryGetHold(rule.GetType(), out module);

                if (hasModule == false)
                    continue;

                ChargeHoldRuleData charge = module.ChargeOf(rule);

                if (charge != null)
                    return charge;
            }

            return null;
        }

        public static bool IsCharged(CombatActionDefinition definition)
        {
            return ChargeOf(definition) != null;
        }

        public static bool ContinuesComboOnHold(CombatActionDefinition definition)
        {
            if (definition == null)
                return false;

            foreach (ActionHoldRuleData rule in definition.HoldRules)
            {
                ActionHoldRuleModule module = null;
                bool hasModule = rule != null && ActionInputRuleModules.Default.TryGetHold(rule.GetType(), out module);

                if (hasModule && module.ContinuesComboOnHold)
                    return true;
            }

            return false;
        }

        public static bool IsCancelledOnRelease(CombatActionDefinition definition, uint chargeTicks)
        {
            if (definition == null)
                return true;

            foreach (ActionReleaseRuleData rule in definition.ReleaseRules)
            {
                ActionReleaseRuleModule module = null;
                bool hasModule = rule != null && ActionInputRuleModules.Default.TryGetRelease(rule.GetType(), out module);

                if (hasModule && module.IsCancelledOnRelease(rule, chargeTicks))
                    return true;
            }

            return false;
        }

        public static bool TryGetReleasePhase(CombatActionDefinition definition, out ActionTriggerPhase phase)
        {
            phase = ActionTriggerPhase.Active;

            if (definition == null)
                return false;

            foreach (ActionReleaseRuleData rule in definition.ReleaseRules)
            {
                ActionReleaseRuleModule module = null;
                bool hasModule = rule != null && ActionInputRuleModules.Default.TryGetRelease(rule.GetType(), out module);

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
