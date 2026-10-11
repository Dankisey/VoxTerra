using System;
using _Project.Code.Shared.Inspector;

namespace _Project.Code.Shared.AI.Conditions
{
    [Serializable]
    [InspectorNameForType("Has Enemy", "Hunts an enemy: sees one, or still remembers one it lost from sight.")]
    public sealed class HasTargetConditionData : MobConditionData
    {
        protected override bool Check(in MobSituation situation)
        {
            return situation.HasTarget;
        }
    }
}
