using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.InputRules
{
    /// <summary>Проверка, хэш и ответ правила нажатия без изменения состояния действия.</summary>
    public abstract class ActionPressRuleModule : ActionInputRuleModule
    {
        public virtual bool StartsOnPress => false;

        public abstract void Validate(ActionPressRuleData rule, CombatActionDefinition action, int index, string owner, List<string> errors);
        public abstract void WriteFields(CombatContentHashWriter writer, ActionPressRuleData rule);
    }

    public abstract class ActionPressRuleModule<T> : ActionPressRuleModule where T : ActionPressRuleData
    {
        public sealed override Type DataType => typeof(T);

        public sealed override void Validate(ActionPressRuleData rule, CombatActionDefinition action, int index, string owner, List<string> errors)
        {
            Validate((T)rule, action, index, owner, errors);
        }

        public sealed override void WriteFields(CombatContentHashWriter writer, ActionPressRuleData rule)
        {
            WriteFields(writer, (T)rule);
        }

        protected abstract void Validate(T rule, CombatActionDefinition action, int index, string owner, List<string> errors);
        protected abstract void WriteFields(CombatContentHashWriter writer, T rule);
    }
}
