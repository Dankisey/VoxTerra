using System;
using _Project.Code.Shared.Inspector;
using UnityEngine;

namespace _Project.Code.Shared.AI.Conditions
{
    [Serializable]
    [InspectorNameForType("All Conditions", "Matches only while every listed condition matches.")]
    public sealed class AllConditionsData : MobConditionData
    {
        [SerializeReference, TypeDropdown] private MobConditionData[] _conditions = Array.Empty<MobConditionData>();

        public AllConditionsData()
        {
        }

        public AllConditionsData(params MobConditionData[] conditions)
        {
            _conditions = conditions;
        }

        protected override bool Check(in MobSituation situation)
        {
            if (_conditions == null || _conditions.Length == 0)
                return false;

            foreach (MobConditionData condition in _conditions)
            {
                if (condition == null || condition.IsMet(situation) == false)
                    return false;
            }

            return true;
        }
    }
}
