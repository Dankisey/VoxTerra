using System;
using _Project.Code.Shared.Inspector;
using UnityEngine;

namespace _Project.Code.Shared.AI.Conditions
{
    [Serializable]
    [InspectorNameForType("Combat Phase", "Matches the combat phase set by the behaviour. Zero is the initial phase.")]
    public sealed class CombatPhaseConditionData : MobConditionData
    {
        [SerializeField] private byte _phase;

        public CombatPhaseConditionData()
        {
        }

        public CombatPhaseConditionData(byte phase)
        {
            _phase = phase;
        }

        protected override bool Check(in MobSituation situation)
        {
            return situation.CombatPhase == _phase;
        }
    }
}
