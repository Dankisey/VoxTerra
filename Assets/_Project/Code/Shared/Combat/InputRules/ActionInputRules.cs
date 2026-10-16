using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Shared.Combat.InputRules
{
    /// <summary>Что значат нажатие, удержание и отпускание кнопки для этого боевого действия.</summary>
    /// <remarks>
    /// Один ответ на каждый вопрос к правилам ввода: их спрашивают шаг владельца, сервер,
    /// валидатор и отображение, и разойдись ответы — владелец и сервер разыграли бы разное действие.
    /// Пустое определение правил не имеет.
    /// </remarks>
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

        /// <summary>Правило заряда действия, или null, если удержание заряд не копит.</summary>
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

        /// <summary>Отменяет ли отпускание действие с таким зарядом.</summary>
        /// <remarks>Отмену спрашивают раньше перехода в фазу: слабый заряд не выпускает ничего.</remarks>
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

        /// <summary>В какую фазу отпускание переводит заряжаемое действие.</summary>
        /// <returns><c>false</c>, если отпускание никуда его не переводит: тогда действие кончается.</returns>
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
