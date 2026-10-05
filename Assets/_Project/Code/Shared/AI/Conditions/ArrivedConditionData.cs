using System;
using _Project.Code.Shared.Inspector;

namespace _Project.Code.Shared.AI.Conditions
{
    /// <summary>Дошло до точки, куда шло, или дальше пути нет.</summary>
    [Serializable]
    [InspectorNameForType("Arrived", "Got to the spot it was walking to, or cannot get any closer.")]
    public sealed class ArrivedConditionData : MobConditionData
    {
        protected override bool Check(in MobSituation situation)
        {
            return situation.HasArrived;
        }
    }
}
