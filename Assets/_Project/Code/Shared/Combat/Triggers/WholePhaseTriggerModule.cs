using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.Triggers
{
    public sealed class WholePhaseTriggerModule : ActionTriggerModule<WholePhaseActionTriggerData>
    {
        private const byte HASH_TAG = 2;
        private const uint ACTION_START = 0u;
        private const int NEVER = 0;
        private readonly CombatActionPhaseReader _combatActionPhaseReader;
        private readonly CombatActionTimeline _combatActionTimeline;

        public WholePhaseTriggerModule(CombatActionPhaseReader combatActionPhaseReaderDependency, CombatActionTimeline combatActionTimelineDependency)
        {
            _combatActionPhaseReader = combatActionPhaseReaderDependency;
            _combatActionTimeline = combatActionTimelineDependency;
        }

        public override byte HashTag => HASH_TAG;
        public override bool IsRepeating => true;

        protected override void Validate(WholePhaseActionTriggerData trigger, CombatActionDefinition definition, string owner, List<string> errors)
        {
            if (_combatActionPhaseReader.HasPhase(definition, trigger.Phase) == false)
                errors.Add(owner + ": phase " + trigger.Phase + " is missing from the action; trigger cannot fire");
        }

        protected override void WriteFields(CombatContentHashWriter writer, WholePhaseActionTriggerData trigger)
        {
            writer.AddByte((byte)trigger.Phase);
        }

        protected override bool TryGetPhaseOf(WholePhaseActionTriggerData trigger, out ActionTriggerPhase phase)
        {
            phase = trigger.Phase;

            return true;
        }

        protected override int FiringCountOf(WholePhaseActionTriggerData trigger, CombatActionDefinition definition)
        {
            bool hasPhase = _combatActionPhaseReader.HasPhase(definition, trigger.Phase);

            return hasPhase ? _combatActionTimeline.LengthOf(definition, trigger.Phase) : NEVER;
        }

        protected override uint FirstFiringOffsetOf(WholePhaseActionTriggerData trigger, CombatActionDefinition definition)
        {
            return _combatActionTimeline.PhaseStartTickOf(definition, ACTION_START, trigger.Phase);
        }

        protected override bool FiresInPhaseStartedAt(WholePhaseActionTriggerData trigger, CombatActionDefinition definition, uint phaseStartTick, uint tick)
        {
            if (_combatActionPhaseReader.HasPhase(definition, trigger.Phase) == false)
                return false;

            uint phaseEndTick = phaseStartTick + (uint)_combatActionTimeline.LengthOf(definition, trigger.Phase);

            return tick >= phaseStartTick && tick < phaseEndTick;
        }
    }
}
