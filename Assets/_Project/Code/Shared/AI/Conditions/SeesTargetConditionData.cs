using System;
using _Project.Code.Shared.Inspector;

namespace _Project.Code.Shared.AI.Conditions
{
    /// <summary>Видит врага прямо сейчас.</summary>
    [Serializable]
    [InspectorNameForType("Sees Enemy", "Sees its enemy right now.")]
    public sealed class SeesTargetConditionData : MobConditionData
    {
        protected override bool Check(in MobSituation situation)
        {
            return situation.HasTarget && situation.SeesTarget;
        }
    }
}
