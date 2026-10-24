using System;
using _Project.Code.Shared.Inspector;

namespace _Project.Code.Shared.AI.Conditions
{
    [Serializable]
    [InspectorNameForType("Enemy In Reach", "A path to the enemy has been found and gets all the way to them.")]
    public sealed class TargetInReachConditionData : MobConditionData
    {
        protected override bool CanAnswer(in MobSituation situation)
        {
            return situation.HasTarget;
        }

        protected override bool Check(in MobSituation situation)
        {
            return situation.TargetReach == MobTargetReach.Reachable;
        }
    }
}
