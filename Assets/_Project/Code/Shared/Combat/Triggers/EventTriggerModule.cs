using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.Triggers
{
    /// <remarks>Событие выбирает исполнитель инструкций по памяти действия; фазовые часы его не запускают.</remarks>
    public sealed class EventTriggerModule : ActionTriggerModule<EventActionTriggerData>
    {
        private const byte HASH_TAG = 3;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(EventActionTriggerData trigger, CombatActionDefinition definition, string owner, List<string> errors)
        {
            if (Enum.IsDefined(typeof(ActionEvent), trigger.Event) == false)
                errors.Add(owner + ": событие " + trigger.Event + " неизвестного вида");
        }

        protected override void WriteFields(CombatContentHashWriter writer, EventActionTriggerData trigger)
        {
            writer.AddByte((byte)trigger.Event);
        }

        protected override bool TryGetEventOf(EventActionTriggerData trigger, out ActionEvent actionEvent)
        {
            actionEvent = trigger.Event;

            return true;
        }
    }
}
