using System;
using _Project.Code.Shared.Inspector;

namespace _Project.Code.Shared.AI.Conditions
{
    /// <summary>Путь к врагу обрывается — ближе подойти нельзя.</summary>
    [Serializable]
    [InspectorNameForType("Enemy Out Of Reach", "The path to the enemy stops short: the creature cannot get to them.")]
    public sealed class TargetOutOfReachConditionData : MobConditionData
    {
        protected override bool CanAnswer(in MobSituation situation)
        {
            return situation.HasTarget;
        }

        protected override bool Check(in MobSituation situation)
        {
            return situation.TargetReach == MobTargetReach.Unreachable;
        }
    }
}
