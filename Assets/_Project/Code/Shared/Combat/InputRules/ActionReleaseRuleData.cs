using System;
using _Project.Code.Shared.Combat.Triggers;
using UnityEngine;

namespace _Project.Code.Shared.Combat.InputRules
{
    [Serializable]
    public abstract class ActionReleaseRuleData
    {
    }

    [Serializable]
    public sealed class GoToPhaseReleaseRuleData : ActionReleaseRuleData
    {
        [Tooltip("Phase the action goes to when the button is let go. The charge stands in for the wind up, so this is the active phase or a later one.")]
        [SerializeField] private ActionTriggerPhase _phase = ActionTriggerPhase.Active;

        public GoToPhaseReleaseRuleData()
        {
        }

        public GoToPhaseReleaseRuleData(ActionTriggerPhase phase)
        {
            _phase = phase;
        }

        public ActionTriggerPhase Phase => _phase;
    }

    [Serializable]
    public sealed class CancelBelowChargeReleaseRuleData : ActionReleaseRuleData
    {
        [Tooltip("Charge, in held ticks, the button must be held for. Let go earlier and the action is cancelled with nothing done.")]
        [Min(0)] [SerializeField] private int _minChargeTicks;

        public CancelBelowChargeReleaseRuleData()
        {
        }

        public CancelBelowChargeReleaseRuleData(int minChargeTicks)
        {
            _minChargeTicks = minChargeTicks;
        }

        public int MinChargeTicks => _minChargeTicks;
    }
}
