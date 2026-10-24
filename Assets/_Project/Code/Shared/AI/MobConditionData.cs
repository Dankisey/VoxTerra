using System;
using UnityEngine;

namespace _Project.Code.Shared.AI
{
    [Serializable]
    public abstract class MobConditionData
    {
        [Tooltip("Turns the answer around: the transition happens when this check fails.")]
        [SerializeField] private bool _isInverted;

        public bool IsInverted => _isInverted;

        public bool IsMet(in MobSituation situation)
        {
            if (CanAnswer(situation) == false)
                return false;

            return Check(situation) != _isInverted;
        }

        public MobConditionData WithInvertedAnswer()
        {
            _isInverted = _isInverted == false;

            return this;
        }

        protected virtual bool CanAnswer(in MobSituation situation)
        {
            return true;
        }

        protected abstract bool Check(in MobSituation situation);
    }
}
