using System;
using _Project.Code.Shared.Inspector;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.AI.Conditions
{
    [Serializable]
    [InspectorNameForType("Enemy Within", "The enemy is closer than the distance. Inverted: farther. Without an enemy neither holds.")]
    public sealed class TargetWithinConditionData : MobConditionData
    {
        [Tooltip("Distance between the feet, in meters.")]
        [Min(0f)] [SerializeField] private float _distance;

        public TargetWithinConditionData()
        {
        }

        public TargetWithinConditionData(float distance)
        {
            _distance = distance;
        }

        public float Distance => _distance;

        protected override bool CanAnswer(in MobSituation situation)
        {
            return situation.HasTarget;
        }

        protected override bool Check(in MobSituation situation)
        {
            float distanceSquared = math.distancesq(situation.Position, situation.TargetPosition);

            return distanceSquared < _distance * _distance;
        }
    }
}
