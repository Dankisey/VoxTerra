using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.InputRules
{
    /// <summary>Проверка, хэш и ответы правила удержания; заряд считает общий ActionCharge.</summary>
    public abstract class ActionHoldRuleModule : ActionInputRuleModule
    {
        public virtual bool ContinuesComboOnHold => false;

        public abstract void Validate(ActionHoldRuleData rule, CombatActionDefinition action, int index, string owner, List<string> errors);
        public abstract void WriteFields(CombatContentHashWriter writer, ActionHoldRuleData rule);
        public abstract ChargeHoldRuleData ChargeOf(ActionHoldRuleData rule);
    }

    public abstract class ActionHoldRuleModule<T> : ActionHoldRuleModule where T : ActionHoldRuleData
    {
        public sealed override Type DataType => typeof(T);

        public sealed override void Validate(ActionHoldRuleData rule, CombatActionDefinition action, int index, string owner, List<string> errors)
        {
            Validate((T)rule, action, index, owner, errors);
        }

        public sealed override void WriteFields(CombatContentHashWriter writer, ActionHoldRuleData rule)
        {
            WriteFields(writer, (T)rule);
        }

        public sealed override ChargeHoldRuleData ChargeOf(ActionHoldRuleData rule)
        {
            return ChargeOf((T)rule);
        }

        protected abstract void Validate(T rule, CombatActionDefinition action, int index, string owner, List<string> errors);
        protected abstract void WriteFields(CombatContentHashWriter writer, T rule);

        protected virtual ChargeHoldRuleData ChargeOf(T rule)
        {
            return null;
        }
    }
}
