using System;
using _Project.Code.Shared.Inspector;
using UnityEngine;

namespace _Project.Code.Shared.AI
{
    [Serializable]
    public sealed class MobTransitionData
    {
        [Tooltip("When to switch.")]
        [SerializeReference, TypeDropdown] private MobConditionData _condition;

        [Tooltip("Which state of this behaviour to switch to.")]
        [MobStateLink] [SerializeField] private string _targetStateKey;

        public MobConditionData Condition => _condition;

        public string TargetStateKey => _targetStateKey;

        public static MobTransitionData To(string targetStateKey, MobConditionData condition)
        {
            return new MobTransitionData
            {
                _condition = condition,
                _targetStateKey = targetStateKey
            };
        }

        public void ApplyConditionForAuthoring(MobConditionData condition)
        {
            _condition = condition;
        }
    }
}
