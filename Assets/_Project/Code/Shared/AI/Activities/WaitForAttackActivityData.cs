using System;
using _Project.Code.Shared.Inspector;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.AI.Activities
{
    /// <summary>Держит расстояние вида до врага, пока стая не разрешит атаку.</summary>
    [Serializable]
    [InspectorNameForType("Wait For Attack", "Keeps its waiting distance from the enemy until the pack allows an attack.")]
    public sealed class WaitForAttackActivityData : MobActivityData
    {
        private const float MOVE_SPEED_SHARE = 1f;
        private const float RETREAT_SPEED_SHARE = 0.4f;
        private const float STOP_DISTANCE = 0f;
        private const uint DIRECTION_COUNT = 4u;
        private const float DEFAULT_DISTANCE_MARGIN = 0.5f;

        [Tooltip("How far from the waiting distance it may stand without stepping again, in meters.")]
        [Min(0f)] [SerializeField] private float _distanceMargin = DEFAULT_DISTANCE_MARGIN;

        public override void Act(in MobSituation situation, ref MobDecision decision)
        {
            if (situation.HasTarget == false)
            {
                decision.Stop();

                return;
            }

            decision.LookAtWhenStopped(situation.TargetPosition);
            float3 away = situation.Position - situation.TargetPosition;
            away.y = 0f;
            float distanceSquared = math.lengthsq(away);
            float distance = math.sqrt(distanceSquared);
            float waitDistance = situation.AttackWaitDistance;
            bool isAtWaitDistance = math.abs(distance - waitDistance) <= _distanceMargin;

            if (isAtWaitDistance)
            {
                decision.Stop();

                return;
            }

            float3 direction = distanceSquared > 0f
                ? away / distance
                : DirectionOf(situation.NetworkId);
            float3 goal = situation.TargetPosition + direction * waitDistance;
            goal.y = situation.Position.y;
            bool isRetreating = distance < waitDistance;

            if (isRetreating)
                decision.LookAt(situation.TargetPosition);

            float speedShare = isRetreating ? RETREAT_SPEED_SHARE : MOVE_SPEED_SHARE;
            decision.GoTo(goal, speedShare, STOP_DISTANCE);
        }

        private static float3 DirectionOf(uint networkId)
        {
            switch (networkId % DIRECTION_COUNT)
            {
                case 0u:
                    return new float3(1f, 0f, 0f);

                case 1u:
                    return new float3(0f, 0f, 1f);

                case 2u:
                    return new float3(-1f, 0f, 0f);

                default:
                    return new float3(0f, 0f, -1f);
            }
        }
    }
}
