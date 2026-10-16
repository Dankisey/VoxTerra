using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.Triggers
{
    public sealed class PhaseDelayTriggerModule : ActionTriggerModule<PhaseDelayActionTriggerData>
    {
        private const byte HASH_TAG = 1;
        private const uint ACTION_START = 0u;
        private const int NEVER = 0;
        private const int ONCE = 1;

        public override byte HashTag => HASH_TAG;

        /// <summary>Общая чистая проверка для валидации, подсчёта и часов срабатывания.</summary>
        public static bool IsInsideItsPhase(PhaseDelayActionTriggerData trigger, CombatActionDefinition definition)
        {
            bool hasPhase = CombatActionTimeline.HasPhase(definition, trigger.Phase);
            bool isWithinPhase = trigger.DelayTicks >= 0 && trigger.DelayTicks < CombatActionTimeline.LengthOf(definition, trigger.Phase);

            return hasPhase && isWithinPhase;
        }

        protected override void Validate(PhaseDelayActionTriggerData trigger, CombatActionDefinition definition, string owner, List<string> errors)
        {
            if (CombatActionTimeline.HasPhase(definition, trigger.Phase) == false)
                errors.Add(owner + ": фазы " + trigger.Phase + " у действия нет, срабатывать не в чем");
            else if (IsInsideItsPhase(trigger, definition) == false)
                errors.Add(owner + ": задержка выводит срабатывание за конец фазы " + trigger.Phase);
        }

        protected override void WriteFields(CombatContentHashWriter writer, PhaseDelayActionTriggerData trigger)
        {
            writer.AddByte((byte)trigger.Phase);
            writer.AddInt(trigger.DelayTicks);
        }

        protected override bool TryGetPhaseOf(PhaseDelayActionTriggerData trigger, out ActionTriggerPhase phase)
        {
            phase = trigger.Phase;

            return true;
        }

        protected override int FiringCountOf(PhaseDelayActionTriggerData trigger, CombatActionDefinition definition)
        {
            return IsInsideItsPhase(trigger, definition) ? ONCE : NEVER;
        }

        protected override uint FirstFiringOffsetOf(PhaseDelayActionTriggerData trigger, CombatActionDefinition definition)
        {
            return CombatActionTimeline.PhaseStartTickOf(definition, ACTION_START, trigger.Phase) + (uint)trigger.DelayTicks;
        }

        protected override bool FiresInPhaseStartedAt(PhaseDelayActionTriggerData trigger, CombatActionDefinition definition, uint phaseStartTick, uint tick)
        {
            bool isInsideItsPhase = IsInsideItsPhase(trigger, definition);

            return isInsideItsPhase && phaseStartTick + (uint)trigger.DelayTicks == tick;
        }
    }
}
