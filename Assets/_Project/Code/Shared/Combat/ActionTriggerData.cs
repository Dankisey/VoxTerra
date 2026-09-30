using System;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Фаза боевого действия, к которой привязан триггер инструкции.</summary>
    /// <remarks>
    /// Свой список, а не <see cref="CombatActionPhase"/>: у боевого действия ровно четыре фазы,
    /// а натяжение, рывок и смерть в выборе инспектора означали бы инструкцию, которая не
    /// сработает никогда. Значения совпадают с <see cref="CombatActionPhase"/>.
    /// </remarks>
    public enum ActionTriggerPhase : byte
    {
        Windup = (byte)CombatActionPhase.Windup,
        Active = (byte)CombatActionPhase.Active,
        Recovery = (byte)CombatActionPhase.Recovery,
        Finish = (byte)CombatActionPhase.Finish
    }

    /// <summary>Когда срабатывает инструкция боевого действия.</summary>
    /// <remarks>
    /// Момент считается из фаз definition (<see cref="ActionTriggerClock"/>), а не ловится по
    /// текущей фазе: фаза длиной в тик сменяется в том же шаге, в котором завелась.
    /// </remarks>
    [Serializable]
    public abstract class ActionTriggerData
    {
    }

    /// <summary>Один раз: в заданный тик от начала фазы.</summary>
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

    /// <summary>Каждый тик фазы, и каждую цель — один раз за запуск действия.</summary>
    /// <remarks>Так бьёт клинок: рез длится несколько тиков, но одну цель задевает однажды.</remarks>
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

    /// <summary>Что должно случиться за запуск действия, чтобы сработала инструкция на событие.</summary>
    /// <remarks>
    /// Список закрытый и растёт по нужде: у каждого события своя проверка в коде
    /// (<c>ActionEventRules</c>). Номера явные — они входят в хэш контента.
    /// </remarks>
    public enum ActionEvent : byte
    {
        [InspectorName("Landed")] Landed = 0,
        [InspectorName("Hit a target")] HitTarget = 1
    }

    /// <summary>Один раз за запуск действия: в тик, когда случилось событие, и только пока действие идёт.</summary>
    /// <remarks>
    /// Момент не выводится из фаз — его решает то, что произошло, поэтому <see cref="ActionTriggerClock"/>
    /// про такой триггер не знает. Решает событие сервер, и владелец его не предсказывает.
    /// </remarks>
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
