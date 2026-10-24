using System;
using _Project.Code.Shared.Combat.Actions;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Triggers
{
    public enum ActionTriggerPhase : byte
    {
        Windup = (byte)CombatActionPhase.Windup,
        Active = (byte)CombatActionPhase.Active,
        Recovery = (byte)CombatActionPhase.Recovery,
        Finish = (byte)CombatActionPhase.Finish
    }

    [Serializable]
    public abstract class ActionTriggerData
    {
    }

    [Serializable]
    public sealed class PhaseDelayActionTriggerData : ActionTriggerData
    {
        [Tooltip("Phase of the action the delay is counted from.")]
        [SerializeField] private ActionTriggerPhase _phase = ActionTriggerPhase.Active;

        [Tooltip("Ticks from the start of the phase. Zero fires the moment the phase begins. Must be shorter than the phase.")]
        [Min(0)] [SerializeField] private int _delayTicks;

        public PhaseDelayActionTriggerData()
        {
        }

        public PhaseDelayActionTriggerData(ActionTriggerPhase phase, int delayTicks)
        {
            _phase = phase;
            _delayTicks = delayTicks;
        }

        public ActionTriggerPhase Phase => _phase;
        public int DelayTicks => _delayTicks;
    }

    [Serializable]
    public sealed class WholePhaseActionTriggerData : ActionTriggerData
    {
        [Tooltip("Phase of the action during which the instruction fires every tick. Each target is taken at most once per use of the action.")]
        [SerializeField] private ActionTriggerPhase _phase = ActionTriggerPhase.Active;

        public WholePhaseActionTriggerData()
        {
        }

        public WholePhaseActionTriggerData(ActionTriggerPhase phase)
        {
            _phase = phase;
        }

        public ActionTriggerPhase Phase => _phase;
    }

    public enum ActionEvent : byte
    {
        [InspectorName("Landed")] Landed = 0,
        [InspectorName("Hit a target")] HitTarget = 1
    }

    [Serializable]
    public sealed class EventActionTriggerData : ActionTriggerData
    {
        [Tooltip("What has to happen for the instruction to fire. Landed: the character touches the ground after being in the air during this action. Hit a target: an instruction of this action took at least one target other than the character itself. Fires at most once per use of the action, and only while the action goes on.")]
        [SerializeField] private ActionEvent _event = ActionEvent.Landed;

        public EventActionTriggerData()
        {
        }

        public EventActionTriggerData(ActionEvent actionEvent)
        {
            _event = actionEvent;
        }

        public ActionEvent Event => _event;
    }
}
