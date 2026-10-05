using System;
using _Project.Code.Shared.Inspector;
using UnityEngine;

namespace _Project.Code.Shared.AI.Conditions
{
    /// <summary>Здоровья меньше заданной доли от полного.</summary>
    [Serializable]
    [InspectorNameForType("Health Below", "Has less health than the share of its full health.")]
    public sealed class HealthBelowConditionData : MobConditionData
    {
        [Tooltip("Share of full health, from 0 to 1.")]
        [Range(0f, 1f)] [SerializeField] private float _share;

        public static HealthBelowConditionData Create(float share)
        {
            return new HealthBelowConditionData
            {
                _share = share
            };
        }

        protected override bool Check(in MobSituation situation)
        {
            return situation.HealthShare < _share;
        }
    }
}
