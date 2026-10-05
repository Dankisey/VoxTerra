using System;
using _Project.Code.Shared.Inspector;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.AI.Conditions
{
    /// <summary>Существо ушло от дома дальше заданного. Без дома — у бродячего — не выполняется никогда.</summary>
    [Serializable]
    [InspectorNameForType("Far From Home", "Went farther from home than the distance. Never holds for a creature without a home.")]
    public sealed class FarFromHomeConditionData : MobConditionData
    {
        [Tooltip("Distance from home, in meters. Generous enough to step back a dozen blocks, short enough not to drag the creature across the map.")]
        [Min(0f)] [SerializeField] private float _distance;

        public static FarFromHomeConditionData Create(float distance)
        {
            return new FarFromHomeConditionData
            {
                _distance = distance
            };
        }

        protected override bool CanAnswer(in MobSituation situation)
        {
            return situation.HasHome;
        }

        protected override bool Check(in MobSituation situation)
        {
            float distanceSquared = math.distancesq(situation.Position, situation.Home);

            return distanceSquared > _distance * _distance;
        }
    }
}
