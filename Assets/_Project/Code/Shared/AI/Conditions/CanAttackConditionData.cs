using System;
using _Project.Code.Shared.Inspector;

namespace _Project.Code.Shared.AI.Conditions
{
    [Serializable]
    [InspectorNameForType("Can Attack", "Could start its attack right now: not knocked out, the previous action is over.")]
    public sealed class CanAttackConditionData : MobConditionData
    {
        protected override bool Check(in MobSituation situation)
        {
            return situation.CanStartAttack;
        }
    }
}
