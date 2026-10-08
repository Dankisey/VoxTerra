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
        private const float DEFAULT_DISTANCE_MARGIN = 0.5f;
        private const float DEFAULT_FLYING_WAIT_HEIGHT = 1.5f;

        [Tooltip("How far from the waiting distance, and for a flying creature from the waiting height, it may stay without moving again, in meters.")]
        [Min(0f)] [SerializeField] private float _distanceMargin = DEFAULT_DISTANCE_MARGIN;

        [Tooltip("How high above the enemy's feet a flying creature waits for its turn, in meters. Walking creatures ignore it.")]
        [Min(0f)] [SerializeField] private float _flyingWaitHeight = DEFAULT_FLYING_WAIT_HEIGHT;

        /// <summary>Высота ожидания летуна над ступнями врага, метры.</summary>
        public float FlyingWaitHeight => _flyingWaitHeight;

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
            float distance = math.length(away);
            float waitDistance = situation.AttackWaitDistance;
            float waitHeight = situation.TargetPosition.y + _flyingWaitHeight;
            bool isAtWaitDistance = math.abs(distance - waitDistance) <= _distanceMargin;
            bool isAtWaitHeight = situation.IsFlying == false || math.abs(situation.Position.y - waitHeight) <= _distanceMargin;

            if (isAtWaitDistance && isAtWaitHeight)
            {
                decision.Stop();

                return;
            }

            float3 goal = situation.TargetPosition + EnemySideFinder.DirectionOf(situation) * waitDistance;

            // Летуну высоту задаёт враг: своя высота как цель поднимала мышь на надбавку тела за каждый путь (отзыв 2026-10-07).
            goal.y = situation.IsFlying ? waitHeight : situation.Position.y;
            bool isRetreating = distance < waitDistance;

            if (isRetreating)
                decision.LookAt(situation.TargetPosition);

            float speedShare = isRetreating ? RETREAT_SPEED_SHARE : MOVE_SPEED_SHARE;
            decision.GoTo(goal, speedShare, STOP_DISTANCE);
        }
    }
}
