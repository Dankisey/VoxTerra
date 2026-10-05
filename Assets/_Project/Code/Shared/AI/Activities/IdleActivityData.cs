using System;
using _Project.Code.Shared.Inspector;

namespace _Project.Code.Shared.AI.Activities
{
    /// <summary>Стоит на месте.</summary>
    [Serializable]
    [InspectorNameForType("Stand Still", "Stops and stays where it is.")]
    public sealed class IdleActivityData : MobActivityData
    {
        public override void Enter(in MobSituation situation, ref MobDecision decision)
        {
            decision.Stop();
        }

        public override void Act(in MobSituation situation, ref MobDecision decision)
        {
        }
    }
}
