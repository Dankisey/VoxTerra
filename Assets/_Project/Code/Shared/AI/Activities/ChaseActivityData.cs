using System;
using _Project.Code.Shared.Inspector;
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

        [Tooltip("Share of the running speed, from 0 to 1.")]
        [Range(0f, 1f)] [SerializeField] private float _speedShare = DEFAULT_SPEED_SHARE;

        [Tooltip("How close to the enemy it stops, in meters. Keep it shorter than the attack reach.")]
        [Min(0f)] [SerializeField] private float _stopDistance = DEFAULT_STOP_DISTANCE;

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
            decision.GoTo(situation.TargetPosition, _speedShare, _stopDistance);
        }
    }
}
