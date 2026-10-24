using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Shared.Combat.Triggers
{
    public sealed class ActionTriggerClock
    {
        private const uint ACTION_START = 0u;
        private const int NEVER = 0;
        private readonly PhaseDelayTriggerModule _phaseDelayTriggerModule;
        private readonly ActionTriggerModules _actionTriggerModules;
        private readonly CombatActionTimeline _combatActionTimeline;

        public ActionTriggerClock(
            ActionTriggerModules actionTriggerModulesDependency,
            CombatActionTimeline combatActionTimelineDependency,
            PhaseDelayTriggerModule phaseDelayTriggerModuleDependency
        )
        {
            _phaseDelayTriggerModule = phaseDelayTriggerModuleDependency;
            _actionTriggerModules = actionTriggerModulesDependency;
            _combatActionTimeline = combatActionTimelineDependency;
        }

        public bool FiresAt(ActionTriggerData trigger, CombatActionDefinition definition, uint actionStartedAtTick, uint tick)
        {
            if (TryGetModule(trigger, out ActionTriggerModule module) == false)
                return false;

            if (module.TryGetPhaseOf(trigger, out ActionTriggerPhase phase) == false)
                return false;

            uint phaseStartTick = _combatActionTimeline.PhaseStartTickOf(definition, actionStartedAtTick, phase);

            return module.FiresInPhaseStartedAt(trigger, definition, phaseStartTick, tick);
        }

        public bool FiresAt(ActionTriggerData trigger, CombatActionDefinition definition, CombatActionState action, uint tick)
        {
            if (TryGetModule(trigger, out ActionTriggerModule module) == false)
                return false;

            if (module.TryGetPhaseOf(trigger, out ActionTriggerPhase phase) == false)
                return false;

            if (_combatActionTimeline.TryGetPhaseStartTick(definition, action, phase, out uint phaseStartTick) == false)
                return false;

            return module.FiresInPhaseStartedAt(trigger, definition, phaseStartTick, tick);
        }

        public bool IsRepeating(ActionTriggerData trigger)
        {
            return TryGetModule(trigger, out ActionTriggerModule module) && module.IsRepeating;
        }

        public bool TryGetEventOf(ActionTriggerData trigger, out ActionEvent actionEvent)
        {
            actionEvent = ActionEvent.Landed;

            return TryGetModule(trigger, out ActionTriggerModule module) && module.TryGetEventOf(trigger, out actionEvent);
        }

        public bool TryGetPhaseOf(ActionTriggerData trigger, out ActionTriggerPhase phase)
        {
            phase = ActionTriggerPhase.Active;

            return TryGetModule(trigger, out ActionTriggerModule module) && module.TryGetPhaseOf(trigger, out phase);
        }

        public bool IsInsideItsPhase(PhaseDelayActionTriggerData trigger, CombatActionDefinition definition)
        {
            return _phaseDelayTriggerModule.IsInsideItsPhase(trigger, definition);
        }

        public int FiringCountOf(ActionTriggerData trigger, CombatActionDefinition definition)
        {
            return TryGetModule(trigger, out ActionTriggerModule module) ? module.FiringCountOf(trigger, definition) : NEVER;
        }

        public uint FirstFiringOffsetOf(ActionTriggerData trigger, CombatActionDefinition definition)
        {
            return TryGetModule(trigger, out ActionTriggerModule module) ? module.FirstFiringOffsetOf(trigger, definition) : ACTION_START;
        }

        public bool FiresInPhaseStartedAt(ActionTriggerData trigger, CombatActionDefinition definition, uint phaseStartTick, uint tick)
        {
            return TryGetModule(trigger, out ActionTriggerModule module)
                && module.FiresInPhaseStartedAt(trigger, definition, phaseStartTick, tick);
        }

        private bool TryGetModule(ActionTriggerData trigger, out ActionTriggerModule module)
        {
            module = null;

            return trigger != null && _actionTriggerModules.TryGet(trigger.GetType(), out module);
        }
    }
}
