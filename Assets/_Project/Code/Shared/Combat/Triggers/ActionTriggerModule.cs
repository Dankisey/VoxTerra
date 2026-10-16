using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.Triggers
{
    /// <summary>Проверка, хэш и правила срабатывания одного вида триггера.</summary>
    /// <remarks>Начало фазы считает общий Timeline; память событий и попаданий остаётся в ECS.</remarks>
    public abstract class ActionTriggerModule
    {
        public abstract Type DataType { get; }
        public abstract byte HashTag { get; }
        public virtual bool IsRepeating => false;

        public abstract void Validate(ActionTriggerData trigger, CombatActionDefinition definition, string owner, List<string> errors);
        public abstract void WriteFields(CombatContentHashWriter writer, ActionTriggerData trigger);
        public abstract bool TryGetPhaseOf(ActionTriggerData trigger, out ActionTriggerPhase phase);
        public abstract bool TryGetEventOf(ActionTriggerData trigger, out ActionEvent actionEvent);
        public abstract int FiringCountOf(ActionTriggerData trigger, CombatActionDefinition definition);
        public abstract uint FirstFiringOffsetOf(ActionTriggerData trigger, CombatActionDefinition definition);
        public abstract bool FiresInPhaseStartedAt(ActionTriggerData trigger, CombatActionDefinition definition, uint phaseStartTick, uint tick);
    }

    public abstract class ActionTriggerModule<T> : ActionTriggerModule where T : ActionTriggerData
    {
        public sealed override Type DataType => typeof(T);

        public sealed override void Validate(ActionTriggerData trigger, CombatActionDefinition definition, string owner, List<string> errors)
        {
            Validate((T)trigger, definition, owner, errors);
        }

        public sealed override void WriteFields(CombatContentHashWriter writer, ActionTriggerData trigger)
        {
            WriteFields(writer, (T)trigger);
        }

        public sealed override bool TryGetPhaseOf(ActionTriggerData trigger, out ActionTriggerPhase phase)
        {
            return TryGetPhaseOf((T)trigger, out phase);
        }

        public sealed override bool TryGetEventOf(ActionTriggerData trigger, out ActionEvent actionEvent)
        {
            return TryGetEventOf((T)trigger, out actionEvent);
        }

        public sealed override int FiringCountOf(ActionTriggerData trigger, CombatActionDefinition definition)
        {
            return FiringCountOf((T)trigger, definition);
        }

        public sealed override uint FirstFiringOffsetOf(ActionTriggerData trigger, CombatActionDefinition definition)
        {
            return FirstFiringOffsetOf((T)trigger, definition);
        }

        public sealed override bool FiresInPhaseStartedAt(ActionTriggerData trigger, CombatActionDefinition definition, uint phaseStartTick, uint tick)
        {
            return FiresInPhaseStartedAt((T)trigger, definition, phaseStartTick, tick);
        }

        protected abstract void Validate(T trigger, CombatActionDefinition definition, string owner, List<string> errors);
        protected abstract void WriteFields(CombatContentHashWriter writer, T trigger);

        protected virtual bool TryGetPhaseOf(T trigger, out ActionTriggerPhase phase)
        {
            phase = ActionTriggerPhase.Active;

            return false;
        }

        protected virtual bool TryGetEventOf(T trigger, out ActionEvent actionEvent)
        {
            actionEvent = ActionEvent.Landed;

            return false;
        }

        protected virtual int FiringCountOf(T trigger, CombatActionDefinition definition)
        {
            return 0;
        }

        protected virtual uint FirstFiringOffsetOf(T trigger, CombatActionDefinition definition)
        {
            return 0u;
        }

        protected virtual bool FiresInPhaseStartedAt(T trigger, CombatActionDefinition definition, uint phaseStartTick, uint tick)
        {
            return false;
        }
    }
}
