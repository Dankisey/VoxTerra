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
        private readonly CombatActionPhaseReader _combatActionPhaseReader;
        private readonly CombatActionTimeline _combatActionTimeline;

        public PhaseDelayTriggerModule(CombatActionPhaseReader combatActionPhaseReaderDependency, CombatActionTimeline combatActionTimelineDependency)
        {
            _combatActionPhaseReader = combatActionPhaseReaderDependency;
            _combatActionTimeline = combatActionTimelineDependency;
        }

        public override byte HashTag => HASH_TAG;

        public bool IsInsideItsPhase(PhaseDelayActionTriggerData trigger, CombatActionDefinition definition)
        {
            bool hasPhase = _combatActionPhaseReader.HasPhase(definition, trigger.Phase);
            bool isWithinPhase = trigger.DelayTicks >= 0 && trigger.DelayTicks < _combatActionTimeline.LengthOf(definition, trigger.Phase);

            return hasPhase && isWithinPhase;
        }

        protected override void Validate(PhaseDelayActionTriggerData trigger, CombatActionDefinition definition, string owner, List<string> errors)
        {
            if (_combatActionPhaseReader.HasPhase(definition, trigger.Phase) == false)
                errors.Add(owner + ": phase " + trigger.Phase + " is missing from the action; trigger cannot fire");
            else if (IsInsideItsPhase(trigger, definition) == false)
                errors.Add(owner + ": delay moves the trigger past the end of phase " + trigger.Phase);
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
            return _combatActionTimeline.PhaseStartTickOf(definition, ACTION_START, trigger.Phase) + (uint)trigger.DelayTicks;
        }

        protected override bool FiresInPhaseStartedAt(PhaseDelayActionTriggerData trigger, CombatActionDefinition definition, uint phaseStartTick, uint tick)
        {
            bool isInsideItsPhase = IsInsideItsPhase(trigger, definition);

            return isInsideItsPhase && phaseStartTick + (uint)trigger.DelayTicks == tick;
        }
    }
}
