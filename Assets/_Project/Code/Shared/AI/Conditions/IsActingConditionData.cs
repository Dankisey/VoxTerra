using System;
using _Project.Code.Shared.Inspector;

namespace _Project.Code.Shared.AI.Conditions
{
    [Serializable]
    [InspectorNameForType("Is Acting", "A combat action, including its recovery, is still running.")]
    public sealed class IsActingConditionData : MobConditionData
    {
        protected override bool Check(in MobSituation situation)
        {
            return situation.IsActing;
        }
    }
}
