using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Shared.Combat.InputRules
{
    /// <summary>Проверка, хэш и ответы отпускания; отмену и переход выполняет владелец действия.</summary>
    public abstract class ActionReleaseRuleModule : ActionInputRuleModule
    {
        public abstract void Validate(ActionReleaseRuleData rule, CombatActionDefinition action, int index, string owner, List<string> errors);
        public abstract void WriteFields(CombatContentHashWriter writer, ActionReleaseRuleData rule);
        public abstract bool IsCancelledOnRelease(ActionReleaseRuleData rule, uint chargeTicks);
        public abstract bool TryGetReleasePhase(ActionReleaseRuleData rule, out ActionTriggerPhase phase);
    }

    public abstract class ActionReleaseRuleModule<T> : ActionReleaseRuleModule where T : ActionReleaseRuleData
    {
        public sealed override Type DataType => typeof(T);

        public sealed override void Validate(ActionReleaseRuleData rule, CombatActionDefinition action, int index, string owner, List<string> errors)
        {
            Validate((T)rule, action, index, owner, errors);
        }

        public sealed override void WriteFields(CombatContentHashWriter writer, ActionReleaseRuleData rule)
        {
            WriteFields(writer, (T)rule);
        }

        public sealed override bool IsCancelledOnRelease(ActionReleaseRuleData rule, uint chargeTicks)
        {
            return IsCancelledOnRelease((T)rule, chargeTicks);
        }

        public sealed override bool TryGetReleasePhase(ActionReleaseRuleData rule, out ActionTriggerPhase phase)
        {
            return TryGetReleasePhase((T)rule, out phase);
        }

        protected abstract void Validate(T rule, CombatActionDefinition action, int index, string owner, List<string> errors);
        protected abstract void WriteFields(CombatContentHashWriter writer, T rule);

        protected virtual bool IsCancelledOnRelease(T rule, uint chargeTicks)
        {
            return false;
        }

        protected virtual bool TryGetReleasePhase(T rule, out ActionTriggerPhase phase)
        {
            phase = ActionTriggerPhase.Active;

            return false;
        }
    }
}
