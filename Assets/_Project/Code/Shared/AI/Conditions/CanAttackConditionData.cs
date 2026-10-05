using System;
using _Project.Code.Shared.Inspector;

namespace _Project.Code.Shared.AI.Conditions
{
    /// <summary>Может начать атаку прямо сейчас: не прерван и прошлое действие кончилось.</summary>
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
