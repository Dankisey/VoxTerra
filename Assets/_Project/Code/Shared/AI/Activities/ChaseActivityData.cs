using System;
using _Project.Code.Shared.Inspector;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.AI.Activities
{
    /// <summary>Бежит к врагу; потеряв его из виду — к месту, где видело последний раз.</summary>
    [Serializable]
    [InspectorNameForType("Chase", "Runs to the enemy, or to the place it saw the enemy last.")]
    public sealed class ChaseActivityData : MobActivityData
    {
        private const float DEFAULT_SPEED_SHARE = 1f;
        private const float DEFAULT_STOP_DISTANCE = 1.2f;
        private const float DEFAULT_FLYING_STOP_DISTANCE = 0.3f;

        [Tooltip("Share of the running speed, from 0 to 1.")]
        [Range(0f, 1f)] [SerializeField] private float _speedShare = DEFAULT_SPEED_SHARE;

        [Tooltip("How close to the enemy it stops, in meters. Keep it shorter than the attack reach.")]
        [Min(0f)] [SerializeField] private float _stopDistance = DEFAULT_STOP_DISTANCE;

        [Tooltip("How close a flying creature comes to its own point beside the enemy, in meters. The point lies on the creature's side at the stop distance from the enemy.")]
        [Min(0f)] [SerializeField] private float _flyingStopDistance = DEFAULT_FLYING_STOP_DISTANCE;

        public float StopDistance => _stopDistance;
        public float FlyingStopDistance => _flyingStopDistance;

        public static ChaseActivityData Create(float stopDistance)
        {
            return new ChaseActivityData
            {
                _stopDistance = stopDistance
            };
        }

        public override void Act(in MobSituation situation, ref MobDecision decision)
        {
            if (situation.HasTarget == false)
            {
                decision.Stop();

                return;
            }

            decision.LookAtWhenStopped(situation.TargetPosition);

            if (situation.IsFlying)
            {
                decision.GoTo(FlyingApproachPointOf(situation), _speedShare, _flyingStopDistance);

                return;
            }

            decision.GoTo(situation.TargetPosition, _speedShare, _stopDistance);
        }

        /// <remarks>
        /// Летуны сверху спускаются над точкой цели; к самому врагу все мыши стаи шли в одну колонку и
        /// спускались по одной (отзыв 2026-10-07). Своя точка на дистанции остановки со своей стороны разводит их.
        /// </remarks>
        private float3 FlyingApproachPointOf(in MobSituation situation)
        {
            float3 side = EnemySideFinder.DirectionOf(situation);

            return situation.TargetPosition + side * _stopDistance;
        }
    }
}
