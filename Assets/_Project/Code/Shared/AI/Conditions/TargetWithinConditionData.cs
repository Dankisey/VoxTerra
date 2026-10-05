using System;
using _Project.Code.Shared.Inspector;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.AI.Conditions
{
    /// <summary>Враг ближе заданного расстояния. Перевёрнутое — «дальше»; без врага не выполняется ни то, ни другое.</summary>
    [Serializable]
    [InspectorNameForType("Enemy Within", "The enemy is closer than the distance. Inverted: farther. Without an enemy neither holds.")]
    public sealed class TargetWithinConditionData : MobConditionData
    {
        [Tooltip("Distance between the feet, in meters.")]
        [Min(0f)] [SerializeField] private float _distance;

        public static TargetWithinConditionData Create(float distance)
        {
            return new TargetWithinConditionData
            {
                _distance = distance
            };
        }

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
